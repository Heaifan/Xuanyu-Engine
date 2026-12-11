using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Camera;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private readonly ContentControl _simulationLabHost = new()
    {
        IsVisible = false, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch
    };
    private bool _simulationLabMode;
    internal bool IsSimulationLabView => _simulationLabMode && _wb.CurrentId == PageId.Simulation &&
        _wb.Project.Current is not null;

    private void AttachSimulationLabView(Grid workspace)
    {
        Grid.SetColumnSpan(_simulationLabHost, 5);
        workspace.Children.Add(_simulationLabHost);
        _topBar.BindSimulationLab(OpenSimulationLabView, CloseSimulationLabView, NavigateProfessionalTool);
        _leftPanel.ProjectPanel.ProjectDialogOwner = this;
        _leftPanel.ProjectPanel.XylPendingEdits = HasProfessionalPendingEdits;
        _leftPanel.ProjectPanel.CloseWithXylDiscard = CloseWithXylDiscard;
        _wb.BeforeProjectClose += PrepareXylProjectClose;
    }

    private void OpenSimulationLabView()
    {
        if (_wb.Project.Current is null)
        { _wb.Log.Write("[XYL/导航] 请先打开项目。"); return; }
        var panel = _xyv.GetSimulationLabWorkspace();
        panel.BindObjectAssets(_wb.Project, _leftPanel.ProjectPanel);
        _simulationLabHost.Content = panel;
        _topBar.SetSimulationLabContent(panel.Toolbar);
        _wb.SetGameCameraKey(GameCameraKey.None, false);
        _workflowMode = false;
        _simulationLabMode = true;
        _wb.Log.Write("[XYL/导航] 进入模拟数学实验视图。");
        if (_wb.CurrentId == PageId.Simulation) SyncUI();
        else _wb.SwitchTo(PageId.Simulation);
    }

    private bool TryOpenXylObject(string path)
    {
        var kind = ProjectResourceTypes.Classify(Path.GetFileName(path), false);
        if (kind is not (ProjectResourceKind.XylObject or ProjectResourceKind.XylModel or ProjectResourceKind.XylCompositeModel or ProjectResourceKind.XylExperiment)) return false;
        OpenSimulationLabView();
        if (_simulationLabHost.Content is XylPanel panel)
        {
            if (kind == ProjectResourceKind.XylObject) panel.OpenObjectAsset(path);
            else if (kind == ProjectResourceKind.XylExperiment) panel.OpenExperimentAsset(path);
            else panel.OpenModelAsset(path);
        }
        return true;
    }

    private void CloseSimulationLabView()
    {
        _simulationLabMode = false;
        _wb.Log.Write("[XYL/导航] 返回模拟世界视口。");
        SyncUI();
    }

    private void ReleaseSimulationLabDock()
    {
        if (_simulationLabHost.Content is XylPanel panel) panel.SetResourceDock(null);
    }

    private void ClearSimulationLabView()
    {
        ReleaseSimulationLabDock();
        if (_simulationLabHost.Content is XylPanel panel) panel.EndObjectSession();
        _simulationLabMode = false;
        _simulationLabHost.Content = null;
        _topBar.SetSimulationLabContent(null);
    }
}