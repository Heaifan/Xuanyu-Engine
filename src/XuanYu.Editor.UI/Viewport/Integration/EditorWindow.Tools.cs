using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private XyvPanel _xyv = new() { IsVisible = false, Focusable = true };
    internal XyvPanel VectorEditor => _xyv;
    internal event Action? VectorEditorChanged;
    private Control[] _normalToolsLayout = [];
    private LogPanel _workspaceLog = null!;
    private GridSplitter _workspaceLogSplit = null!, _resourceDockSplit = null!;
    private bool _normalLogFold, _toolsLogFold = true, _workflowPreviousLogFold;
    private bool _resourceInspectorActive;
    private PageId? _resourcePage;

    private void AttachTools(Grid workspace, LogPanel bottom, GridSplitter bottomSplit,
        Control viewport, Control right, GridSplitter leftSplit, GridSplitter rightSplit)
    {
        _normalToolsLayout = [viewport, right, rightSplit];
        _workspaceLog = bottom; _workspaceLogSplit = bottomSplit; _resourceDockSplit = leftSplit;
        AttachWorldEntityView(workspace);
        AttachSimulationLabView(workspace);
        AttachWorkflowView(workspace);
        BindToolPanel(workspace); BindExternalFileDrop();
        _leftPanel.ProjectPanel.ToolResourceOpenRequested += path =>
        {
            if (TryOpenXysAsset(path) || TryOpenWorkflow(path) || TryOpenXylObject(path)) return;
            if (Path.GetExtension(path).Equals(".svg", StringComparison.OrdinalIgnoreCase)) _wb.SwitchTo(PageId.Tools);
            _xyv.OpenProjectToolResource(path);
        };
        _leftPanel.ResourceFocusRequested += active =>
        { _resourceInspectorActive = active; RefreshResourceInspector(); };
        viewport.AddHandler(InputElement.PointerPressedEvent, (_, _) =>
        { _resourceInspectorActive = false; RefreshResourceInspector(); }, RoutingStrategies.Tunnel);
        _wb.Project.Changed += () => { BindToolPanel(workspace); SyncUI(); };
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Handled || TrySaveAllShortcut(e) || _wb.Project.Current is null) return;
            if (IsWorkflowView && IsSaveShortcut(e) &&
                _workflowHost.Content is XyrWorkflowPanel workflowPanel)
            { workflowPanel.SaveAsset(); e.Handled = true; return; }
            if (ShortcutBlocked(e)) return;
            if (IsWorkflowView && _workflowHost.Content is XyrWorkflowPanel closePanel)
                closePanel.HandleCloseDocumentKey(this, e);
            if (e.Handled) return;
            if (_leftPanel.ResourceDock.IsKeyboardFocusWithin) return;
            if (IsWorldEntityView) _xyv.HandleWorkspaceShortcut(e, _topBar, 2);
            else if (IsSimulationLabView) _xyv.HandleWorkspaceShortcut(e, _topBar, 3);
            else if (IsWorkflowView) _xyv.HandleWorkspaceShortcut(e, _topBar, 4);
            else if (_wb.CurrentId == PageId.Project) _xyv.HandleWorkspaceShortcut(e, _topBar);
            else if (_xyv.IsVisible) _xyv.HandleWorkspaceShortcut(e);
        }, RoutingStrategies.Tunnel);
    }
    private void BindToolPanel(Grid workspace)
    {
        if (ReferenceEquals(_xyv.ProjectStorage, _wb.Project.Resources) && workspace.Children.Contains(_xyv)) return;
        ClearWorldEntityView();
        ClearSimulationLabView();
        ClearWorkflowView();
        bool visible = _xyv.IsVisible;
        var next = new XyvPanel(_wb.Project.Resources) { IsVisible = visible, Focusable = true };
        _xyv.EndProject(); workspace.Children.Remove(_xyv);
        _xyv = next;
        if (_wb.Project.Current is null) _xyv.ShowProjectStartup(_leftPanel.ProjectPanel);
        _xyv.AssetInUse = id => _wb.Scene.UsesManagedAsset(id);
        _xyv.NavigateToolRequested = NavigateProfessionalTool;
        Grid.SetColumnSpan(_xyv, 5); workspace.Children.Add(_xyv);
        _topBar.SetToolsContent(_xyv.Toolbar);
        _xyv.PropertyChanged += (_, e) =>
        { if (e.Property == Border.ChildProperty && _wb.CurrentId == PageId.Tools) UpdateResourceDock(true); };
        VectorEditorChanged?.Invoke();
        _wb.Log.Write(_wb.Project.Current is { } project ? $"[XYA/工具] 已绑定项目：{project.RootPath}" : "[XYA/工具] 已解除项目绑定");
    }
    private void UpdateResourceDock(bool tools)
    {
        if (_resourcePage != _wb.CurrentId)
        { _resourcePage = _wb.CurrentId; _resourceInspectorActive = false; }
        _leftPanel.IsVisible = _resourceDockSplit.IsVisible = !tools && !IsWorldEntityView && !IsSimulationLabView;
        if (tools && _wb.Project.Current is not null && !_xyv.IsEntityTool)
        {
            _leftPanel.ReleaseResourceDock();
            var dock = _leftPanel.ResourceDock;
            dock.SetWorkspace(_xyv.IsVectorTool ? XuanYu.Editor.Xya.ProjectResourceScope.Graphics :
                XuanYu.Editor.Xya.ProjectResourceScope.All, _wb.IsSimulating);
            if (!_xyv.SetProjectDock(dock)) _wb.Log.Write("[XYA/工具] 未找到专业 LEFT 布局，资源区未接入。");
        }
        else _xyv.SetProjectDock(null);
        Grid.SetColumn(_xyv, 0); Grid.SetColumnSpan(_xyv, 5);
        RefreshResourceInspector();
    }
}
