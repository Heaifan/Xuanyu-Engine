using Avalonia.Input;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private XysAssetEditDocument? _independent;
    private Guid _independentId;
    private LeftProjectPanel? _independentCommands;
    private XysEditDocument? _legacyDocument;
    private Guid? _legacyPackageId;
    private string? _legacyPath;
    internal bool HasIndependentAsset => _independent is not null;
    internal bool HasIndependentPendingEdits => _independent is not null &&
        (_independent.IsDirty || _draft || (_source.Text ?? "") != _sourceSnapshot);

    internal void OpenIndependentAsset(string path, LeftProjectPanel commands, Action? afterOpen = null) => Run(() =>
    {
        var resources = RequireProjectStorage();
        if (_independent is not null && resources.ReadIdentity(path) == _independentId) { afterOpen?.Invoke(); return; }
        void Open()
        {
            var (id, document) = resources.OpenXysAsset(path);
            var workspace = BuildIndependentWorkspace(resources, id, document);
            if (_independent is null)
            {
                RequireValidSource();
                _legacyDocument = _document; _legacyPackageId = _packageId; _legacyPath = _path;
            }
            _timer.Stop();
            _independent = document; _independentId = id; _independentCommands = commands;
            _document = new XysEditDocument(workspace); _packageId = null; _path = path;
            SelectIndependentDefinition(document.Asset); Refresh(true);
            commands.LocateToolResource(path); afterOpen?.Invoke();
        }
        if (HasIndependentPendingEdits)
            commands.ShowPrompt("切换资产", "当前资产有未保存修改。", null, "放弃并切换", () => Run(Open), this, dangerous: true);
        else Open();
    });

    private void SaveIndependent(bool choose)
    {
        if (choose) throw new InvalidOperationException("独立资产请使用项目资源管理复制，保存写回当前文件。");
        string path = RequireProjectStorage().SaveXysAsset(_independentId, _independent!);
        _path = path; Refresh(true); _independentCommands?.RefreshToolTree(path); ReloadResourceBrowser();
    }

    private void LeaveIndependentForPackage()
    {
        if (!HasIndependentAsset) return;
        if (HasIndependentPendingEdits)
            throw new InvalidOperationException("请先保存当前独立资产，再打开资源包。");
        RestoreLegacyDocument(); Refresh(true);
    }

    private void RestoreLegacyDocument()
    {
        if (_legacyDocument is null) return;
        _document = _legacyDocument; _packageId = _legacyPackageId; _path = _legacyPath;
        _legacyDocument = null; _legacyPackageId = null; _legacyPath = null;
        _independent = null; _independentCommands = null; _independentPaths.Clear();
        _section = "properties"; _mode = 0; _resource = _field = _v2Field = _sourcePropertyKey = "";
    }

    private void ResetIndependentProject()
    {
        RestoreLegacyDocument();
        ResetResourceBrowser();
    }

    private string IndependentCaption() => "独立资产 · " + System.IO.Path.GetFileName(_path) +
        (HasIndependentPendingEdits ? " · 未保存 *" : " · 已保存");

    // Existing source and toolbar handlers now dispatch through XysEditDocument.
    internal bool HandleIndependentKeys(KeyEventArgs e) => false;
}