using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Camera;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private readonly ContentControl _workflowHost = new() { IsVisible = false,
        HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
    private bool _workflowMode;
    internal bool IsWorkflowView => _workflowMode && _wb.CurrentId == PageId.Simulation &&
        !_wb.IsSimulating && _wb.Project.Current is not null;

    private void AttachWorkflowView(Grid workspace)
    {
        Grid.SetColumn(_workflowHost, 2); Grid.SetColumnSpan(_workflowHost, 3); workspace.Children.Add(_workflowHost);
        _topBar.BindWorkflow(OpenWorkflowView, CloseWorkflowView, NavigateProfessionalTool);
        _workspaceLog.MechanismDiagnosticsOpened += () =>
        {
            var row = workspace.RowDefinitions[Grid.GetRow(_workspaceLog)];
            double height = Math.Min(240, workspace.Bounds.Height - 166);
            if (height > row.ActualHeight) row.Height = new GridLength(height);
        };
        Closed += (_, _) => ReleaseWorkflowDiagnostics();
    }
    private void OpenWorkflowView()
    {
        if (_wb.IsSimulating || _wb.Project.Current is null)
        { _wb.Log.Write("[XYR/导航] 请先打开项目并停止模拟。"); return; }
        _simulationLabMode = false;
        if (_workflowHost.Content is not XyrWorkflowPanel panel)
        { panel = new XyrWorkflowPanel(_wb.Project.Resources!, _leftPanel.ProjectPanel, text => _wb.Log.Write(text), _workspaceLog,
            () => _wb.World, () => _wb.Scene.Objects.Select(o => (o.Id, o.Name))); _workflowHost.Content = panel; }
        else panel.RefreshProjectRegistry();
        _topBar.SetWorkflowContent(panel.Toolbar);
        _workspaceLog.BindMechanismCommands(panel.RunDiagnosticPreview, panel.RunDiagnosticDebug, panel.RunDiagnosticFast);
        _wb.SetGameCameraKey(GameCameraKey.None, false); _workflowMode = true;
        _wb.Log.Write("[XYR/导航] 进入机制工作流编辑视图。");
        if (_wb.CurrentId == PageId.Simulation) SyncUI(); else _wb.SwitchTo(PageId.Simulation);
    }
    private void CloseWorkflowView()
    { _workflowMode = false; _wb.Log.Write("[XYR/导航] 返回模拟世界视口。"); SyncUI(); }
    private void ClearWorkflowView()
    {
        if (_workflowHost.Content is not null) _wb.Log.Write("[XYR/草稿] 项目切换，机制编辑会话已释放。");
        ReleaseWorkflowDiagnostics();
        _workflowMode = false; _workflowHost.Content = null; _topBar.SetWorkflowContent(null);
    }

    private bool TryOpenWorkflow(string path)
    {
        if (ProjectResourceTypes.Classify(Path.GetFileName(path), false) != ProjectResourceKind.XyrWorkflow)
            return false;
        if (_wb.IsSimulating || _wb.Project.Current is null)
        { _wb.Log.Write("[XYR/导航] 请先打开项目并停止模拟。"); return true; }
        OpenWorkflowView();
        if (_workflowHost.Content is XyrWorkflowPanel panel) panel.OpenAsset(path);
        return true;
    }
    private void ReleaseWorkflowDiagnostics()
    {
        if (_workflowHost.Content is XyrWorkflowPanel panel) panel.ClearDiagnostics();
        _workspaceLog.SetMechanismWorkspace(false);
    }
    private bool HasWorkflowPendingEdits() =>
        _workflowHost.Content is XyrWorkflowPanel panel && panel.HasPendingEdits;
}