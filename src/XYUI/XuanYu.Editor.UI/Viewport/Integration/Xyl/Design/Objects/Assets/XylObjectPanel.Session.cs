using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private ProjectContext? _context;
    private bool _restoring;
    internal double LeftWidth { get; set; } = 260;
    internal Action? ViewChanged { get; set; }
    internal Action? BeforeViewChanged { get; set; }
    internal bool HasPendingEdits => _sourceDraft || (_json.Text ?? "") != _acceptedSource ||
        _fieldPending?.Invoke() == true || _descriptionPending?.Invoke() == true ||
        _objects.Objects.Any(o => _assets?.IsSaved(o) != true);
    private void RestoreWorkspace()
    {
        var context = _context!; var state = context.Current!.Manifest.XylWorkspace;
        _restoring = true;
        IReadOnlyList<string> issues;
        try
        {
            issues = XylWorkspaceRestore.Restore(context.Resources!, RequireAssets(), state);
            var objects = _objects.Objects.ToArray();
            foreach (var item in objects)
                if (state is null || state.Expanded.Contains(_assets!.AssetId(item.Id)!.Value)) _expanded.Add(item.Id);
            var selected = objects.FirstOrDefault(o => _assets!.AssetId(o.Id) == state?.Selected) ?? objects.FirstOrDefault();
            _selected = selected?.Id;
            _property = selected?.Properties.FirstOrDefault(p => p.Id == state?.Property)?.Id;
            LeftWidth = Math.Clamp(state?.LeftWidth ?? 260, 180, 480);
            _rightWidth = Math.Clamp(state?.RightWidth ?? 260, 220, 600);
            SetViewMode(state is { ViewMode: >= 0 and <= 2 } ? state.ViewMode : 1);
            RenderRows(); Inspect(); SyncObjectSource();
        }
        finally { _restoring = false; }
        if (issues.Count > 0) _status("恢复对象：" + string.Join("；", issues));
        else PersistWorkspace();
    }
    internal void PersistWorkspace(bool required = false)
    {
        if (_restoring || _context is not { Resources: not null } context || _assets is not { } assets) return;
        Guid[] loaded = _objects.Objects.Select(o => assets.AssetId(o.Id)).OfType<Guid>().ToArray();
        Guid[] expanded = _expanded.Select(id => assets.AssetId(id)).OfType<Guid>().Where(loaded.Contains).ToArray();
        Guid? selected = _selected is Guid id ? assets.AssetId(id) : null;
        try { context.SetXylWorkspace(new(loaded, expanded, selected, _property, _viewMode, LeftWidth, _rightWidth)
            { MathLayouts = context.Current!.Manifest.XylWorkspace?.MathLayouts }); }
        catch (Exception error) when (!required) { _status("工作台状态保存失败：" + error.Message); }
    }
    internal void CaptureRightWidth()
    {
        if (ColumnDefinitions[4].ActualWidth >= 220)
            _rightWidth = ColumnDefinitions[4].ActualWidth;
    }

    internal void SaveBoundAssets(List<string> issues, Action<string, Action> attempt)
    {
        ApplyObjectSource(); RequireObjectClean(); _commitField?.Invoke(); _commitDescription?.Invoke();
        var assets = RequireAssets();
        foreach (var item in _objects.Objects.ToArray())
        {
            if (!assets.IsLinked(item.Id)) { issues.Add("XYL 对象：" + item.Name + " 尚未绑定资产。"); continue; }
            if (!assets.IsSaved(item)) attempt("XYL 对象：" + item.Name, () => FinishAssetSave(assets.Save(item.Id)));
        }
    }
}
