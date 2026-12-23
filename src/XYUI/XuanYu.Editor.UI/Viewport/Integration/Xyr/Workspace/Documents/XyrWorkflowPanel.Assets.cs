using Avalonia.Controls;
using Avalonia.Threading;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private readonly ProjectResources _resources;
    private readonly LeftProjectPanel _assets;
    private readonly TextBlock _assetHeading = Text("");
    private XyrWorkflowDocument _active = new();
    private readonly List<XyrWorkflowDocument> _documents = [];
    internal bool HasPendingEdits => _documents.Any(d => d.IsDirty) || _inlineDirty?.Invoke() == true || (_json.Text ?? "") != _acceptedSource;

    private void RefreshAssetHeading()
    {
        SyncSourceIfChanged();
        if (_diagnostics is { } view && !view.MatchesDocument) ClearDiagnostics();
        _assetHeading.Text = DocumentName(_active) + (_active.IsDirty || _inlineDirty?.Invoke() == true
            ? " · 未保存 *" : _active.AssetId is null ? " · 未保存" : " · 已保存");
        RefreshDocumentTabs();
    }
    private void FocusInspectorField(bool comment)
    {
        SwitchRight(2);
        Dispatcher.UIThread.Post(() => (comment ? _commentField : _firstInspectorField)?.Focus());
    }
    private void NewAsset()
    {
        var document = new XyrWorkflowDocument(); _documents.Add(document);
        SwitchDocument(document); Notice("已新建机制草稿。");
    }
    internal void OpenAsset(string path) => Run(() =>
    {
        var asset = _resources.OpenXyrWorkflow(path);
        if (!XyrWorkflowDraft.SupportsSteps(asset.Steps, _registry))
            throw new InvalidOperationException("机制与当前积木快照不兼容，请关闭相关机制后重新进入 XYR。");
        var document = _documents.FirstOrDefault(d => d.AssetId == asset.AssetId);
        if (document is null)
        { document = new XyrWorkflowDocument(asset.AssetId, path, asset.Steps); _documents.Add(document); }
        document.Path = path;
        if (ReferenceEquals(document, _active)) { RefreshAssetHeading(); _assets.LocateToolResource(path); }
        else SwitchDocument(document);
        Notice("已打开机制：" + path);
    });
    internal void SaveAsset() => Run(() => { FlushInline(); RequireSourceClean(); SaveDraft(); });
    private void SaveDraft()
    {
        if (_active.AssetId is not Guid id) { SaveAsDraft(); return; }
        CompleteSave(_resources.UpdateXyrWorkflow(id, _draft.Steps), id);
    }
    private void SaveAsDraft()
    {
        var name = new TextBox { Text = _active.Path is null ? "新建机制" : Path.GetFileNameWithoutExtension(_active.Path) + "_副本" };
        _assets.ShowPrompt("保存机制资产", "保存位置：Simulation/Mechanisms", name, "保存", () =>
        {
            string path = _resources.CreateXyrWorkflow(name.Text ?? "", _draft.Steps);
            CompleteSave(path, _resources.ReadIdentity(path)!.Value);
        }, this);
    }
    private void CompleteSave(string path, Guid id)
    {
        _active.MarkSaved(id, path); RefreshAssetHeading(); _assets.RefreshToolTree(path); _assets.LocateToolResource(path);
        Notice("已保存机制：" + path);
    }

    internal void SaveBoundAssets(List<string> issues, Action<string, Action> attempt)
    {
        FlushInline(); RequireSourceClean();
        foreach (var document in _documents.ToArray())
        {
            if (!document.IsDirty) continue;
            if (document.AssetId is not Guid id || document.PendingSource is not null)
            { issues.Add("XYR：" + DocumentName(document) + " 尚未绑定或有未提交源码。"); continue; }
            attempt("XYR：" + DocumentName(document), () =>
            {
                string path = _resources.UpdateXyrWorkflow(id, document.Draft.Steps);
                if (ReferenceEquals(document, _active)) CompleteSave(path, id);
                else { document.MarkSaved(id, path); _assets.RefreshToolTree(path); }
            });
        }
        RefreshAssetHeading();
    }
}