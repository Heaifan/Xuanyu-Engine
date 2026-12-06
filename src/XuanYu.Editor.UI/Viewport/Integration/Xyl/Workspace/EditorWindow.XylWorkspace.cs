using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Camera;
using XuanYu.Editor.Pages;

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
    }

    private void OpenSimulationLabView()
    {
        if (_wb.Project.Current is null)
        { _wb.Log.Write("[XYL/导航] 请先打开项目。"); return; }
        var panel = _xyv.GetSimulationLabWorkspace();
        _simulationLabHost.Content = panel;
        _topBar.SetSimulationLabContent(panel.Toolbar);
        _wb.SetGameCameraKey(GameCameraKey.None, false);
        _simulationLabMode = true;
        _wb.Log.Write("[XYL/导航] 进入模拟数学实验视图。");
        if (_wb.CurrentId == PageId.Simulation) SyncUI();
        else _wb.SwitchTo(PageId.Simulation);
    }

    private void CloseSimulationLabView()
    {
        _simulationLabMode = false;
        _wb.Log.Write("[XYL/导航] 返回模拟世界视口。");
        SyncUI();
    }

    private void ClearSimulationLabView()
    {
        _simulationLabMode = false;
        _simulationLabHost.Content = null;
        _topBar.SetSimulationLabContent(null);
    }
}