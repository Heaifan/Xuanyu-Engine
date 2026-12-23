using Avalonia.Controls;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private XylObjectAssets? _assets;
    private LeftProjectPanel? _assetCommands;

    internal bool BindAssets(ProjectContext context, LeftProjectPanel commands)
    {
        if (_assets is not null) return false;
        _context = context; _assets = new XylObjectAssets(context.Resources!, _objects);
        if (!ReferenceEquals(_assetCommands, commands))
        {
            if (_assetCommands is not null) _assetCommands.ResourceFilesChanged -= ReconcileAssetFiles;
            _assetCommands = commands;
            commands.ResourceFilesChanged += ReconcileAssetFiles;
        }
        RestoreWorkspace(); return true;
    }
    internal void EndAssetSession()
    {
        if (_assetCommands is not null) _assetCommands.ResourceFilesChanged -= ReconcileAssetFiles;
        _sourceTimer.Stop(); _assets = null; _assetCommands = null; _context = null;
    }
    internal void OpenAsset(string path) => Run(() =>
    {
        RequireObjectClean(); _commitField?.Invoke(); _commitDescription?.Invoke();
        Guid id = RequireAssets().Open(path);
        _expanded.Add(id); _search.Text = ""; RenderRows();
        Select(id, null); Inspect(); SyncObjectSource();
        _assetCommands?.LocateToolResource(path);
        PersistWorkspace(); _status("已打开对象资产：" + Path.GetFileName(path));
    });
    private XylObjectAssets RequireAssets() => _assets ?? throw new InvalidOperationException("请先打开项目。");

    private void SaveSelected()
    {
        ApplyObjectSource(); RequireObjectClean(); _commitField?.Invoke(); _commitDescription?.Invoke();
        Guid id = _selected ?? throw new InvalidOperationException("请先选择要保存的对象。");
        var assets = RequireAssets();
        if (assets.IsLinked(id)) { FinishAssetSave(assets.Save(id)); return; }
        ShowAssetName(id, false);
    }
    private void SaveSelectedAs()
    {
        ApplyObjectSource(); RequireObjectClean(); _commitField?.Invoke(); _commitDescription?.Invoke();
        Guid id = _selected ?? throw new InvalidOperationException("请先选择要另存的对象。");
        ShowAssetName(id, true);
    }
    private void ShowAssetName(Guid id, bool copy)
    {
        var assets = RequireAssets();
        var commands = _assetCommands ?? throw new InvalidOperationException("资源浏览器未接入。");
        var name = new TextBox { Text = _objects.Get(id).Name + (copy ? "_副本" : "") };
        commands.ShowPrompt(copy ? "另存为独立对象" : "保存对象资产", "保存至 Lab/Objects（.xyobj）",
            name, "保存", () =>
            {
                if (!ReferenceEquals(_assets, assets)) throw new InvalidOperationException("当前项目已改变。");
                ApplyObjectSource(); RequireObjectClean();
                if (copy)
                {
                    var result = assets.SaveAs(id, name.Text ?? "");
                    _expanded.Add(result.ObjectId); _search.Text = ""; RenderRows(); Select(result.ObjectId, null);
                    SyncObjectSource(); FinishAssetSave(result.Path);
                }
                else FinishAssetSave(assets.Save(id, name.Text ?? ""));
            }, this);
    }
    private void FinishAssetSave(string path)
    {
        RefreshObjectSourceRows(_objects.Objects.Select(o => o.Id).ToHashSet());
        SyncObjectSource();
        _assetCommands?.RefreshToolTree(path);
        _assetCommands?.LocateToolResource(path);
        PersistWorkspace(); _status("已保存对象资产：" + Path.GetFileName(path));
    }
    private void RefreshAssetSummary()
    {
        int total = _objects.Objects.Count;
        int linked = _objects.Objects.Count(o => _assets?.IsLinked(o.Id) == true);
        int saved = _objects.Objects.Count(o => _assets?.IsSaved(o) == true);
        _summary.Text = $"{total} 个对象 · {_objects.Objects.Sum(o => o.Properties.Count)} 个属性 · 已保存 {saved} · 已修改 {linked - saved} · 未保存 {total - linked}";
    }

    internal void SaveCurrentAsset() => Run(() => { if (_experimentCopy) ApplyExperimentCopy(); else SaveSelected(); });
}