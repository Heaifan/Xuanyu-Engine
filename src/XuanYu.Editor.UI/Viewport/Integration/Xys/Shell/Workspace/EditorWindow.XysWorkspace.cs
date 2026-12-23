using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private readonly ContentControl _worldEntityHost = new()
    {
        IsVisible = false, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch
    };
    private bool _worldEntityMode, _professionalLayout;
    internal bool IsWorldEntityView => _worldEntityMode && _wb.CurrentId == PageId.World &&
        !_wb.IsSimulating && _wb.Project.Current is not null;
    internal event Action? WorldEntityViewChanged;

    private void AttachWorldEntityView(Grid workspace)
    {
        Grid.SetColumnSpan(_worldEntityHost, 5);
        workspace.Children.Add(_worldEntityHost);
        _topBar.BindWorldEntity(OpenWorldEntityView, CloseWorldEntityView, NavigateProfessionalTool);
    }

    private void OpenWorldEntityView()
    {
        if (_wb.IsSimulating || _wb.Project.Current is null)
        { _wb.Log.Write("[XYS/导航] 请先打开项目并停止模拟。"); return; }
        var panel = _xyv.GetWorldEntityWorkspace();
        panel.ResourcePackageCreated = () => { _ = ProjectCommands.RefreshProjectAsync(); };
        _worldEntityHost.Content = panel;
        _topBar.SetWorldEntityContent(panel.Toolbar);
        _worldEntityMode = true;
        _wb.Log.Write("[XYS/导航] 进入世界实体模板编辑视图。");
        if (_wb.CurrentId == PageId.World) SyncUI();
        else _wb.SwitchTo(PageId.World);
        if (!panel.HasIndependentAsset) panel.OpenDefaultProjectPackage();
        panel.BindResourceBrowser(_wb.Project.Resources!, next => TryOpenXysAsset(next), ProjectCommands);
    }
    private void CloseWorldEntityView()
    {
        _worldEntityMode = false;
        _wb.Log.Write("[XYS/导航] 返回世界场景视口。");
        SyncUI();
    }

    private void ClearWorldEntityView()
    {
        _worldEntityMode = false;
        _worldEntityHost.Content = null;
        _topBar.SetWorldEntityContent(null);
    }

    private void SetToolsLayout(bool tools)
    {
        if (_wb.CurrentId != PageId.World || _wb.IsSimulating || _wb.Project.Current is null)
            _worldEntityMode = false;
        if (_wb.CurrentId != PageId.Simulation || _wb.Project.Current is null)
            _simulationLabMode = false;
        if (_wb.CurrentId != PageId.Simulation || _wb.Project.Current is null)
            _workflowMode = false;
        bool workflow = IsWorkflowView;
        bool entity = IsWorldEntityView, lab = IsSimulationLabView, full = tools || entity || lab || workflow;
        bool entityChanged = _worldEntityHost.IsVisible != entity;
        bool wasWorkflow = _workflowHost.IsVisible;
        if (wasWorkflow && !workflow)
        { ReleaseWorkflowDiagnostics(); _workspaceLog.SetFolded(_workflowPreviousLogFold); }
        if (_professionalLayout != full || workflow != wasWorkflow)
        {
            foreach (var control in new Control[] { _workspaceLog, _workspaceLogSplit })
            {
                Grid.SetColumn(control, full && !workflow ? 0 : 2);
                Grid.SetColumnSpan(control, full && !workflow ? 5 : 3);
            }
        }
        if (_professionalLayout != full)
        {
            if (full) _normalLogFold = _workspaceLog.IsFolded;
            else _toolsLogFold = _workspaceLog.IsFolded;
            foreach (var control in _normalToolsLayout) control.IsVisible = !full;
            _workspaceLog.SetFolded(full ? _toolsLogFold : _normalLogFold);
            _professionalLayout = full;
        }
        if (workflow && !wasWorkflow)
        {
            _workflowPreviousLogFold = _workspaceLog.IsFolded;
            _workspaceLog.SetFolded(false); _workspaceLog.SetMechanismWorkspace(true);
        }
        _xyv.IsVisible = tools;
        _worldEntityHost.IsVisible = entity;
        _simulationLabHost.IsVisible = lab;
        _workflowHost.IsVisible = workflow;
        _topBar.SetWorldEntityActive(entity);
        _topBar.SetSimulationLabActive(lab);
        _topBar.SetWorkflowActive(workflow);
        UpdateResourceDock(tools);
        if (entityChanged) WorldEntityViewChanged?.Invoke();
    }
}