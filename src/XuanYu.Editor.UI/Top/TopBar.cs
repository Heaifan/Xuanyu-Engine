using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Simulation;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

public sealed class TopBar : Border
{
    private readonly TopPageTabs _pages;
    private readonly TextBlock _status = new()
    {
        Text = "XYE / EDITOR", Foreground = EditorTheme.TextMuted, FontSize = 11,
        VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right
    };
    private readonly TopToolRow _tools;
    private readonly SceneFileCommands _scene;
    internal SimulationMenu Simulation { get; }

    public TopBar(Workbench wb, Window owner, Action createCube, Action? createUnit = null)
    {
        Background = EditorTheme.PanelBg; BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(0, 0, 0, 1);
        var first = new Grid { ColumnDefinitions = new("*,Auto,*"), Margin = new Thickness(6, 0) };
        var scene = _scene = new SceneFileCommands(owner, wb);
        owner.Closing += (_, e) =>
        {
            if (e.Cancel || wb.Project.Current is null) return;
            try
            {
                if (wb.IsSimulating) wb.StopSimulation();
                wb.Log.Write("[XYA/退出] 开始自动保存活动场景。");
                wb.SaveProjectScene();
                wb.Log.Write("[XYA/退出] 自动保存成功。");
            }
            catch (Exception error)
            {
                e.Cancel = true;
                wb.Log.Write($"[XYA/退出] 场景保存失败，已取消退出：{error.Message}");
            }
        };
        var simulation = Simulation = new SimulationMenu(owner, wb);
        var menu = TopMenuBar.Create(owner, wb, scene, simulation);
        menu.HorizontalAlignment = HorizontalAlignment.Left;
        var left = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center, Spacing = 6, Children = { EditorBrand.CreateImage(24), menu } };
        _pages = new TopPageTabs(wb);
        Grid.SetColumn(_pages, 1);
        Grid.SetColumn(_status, 2);
        first.Children.Add(left); first.Children.Add(_pages); first.Children.Add(_status);
        _tools = new TopToolRow(wb, scene, simulation, createCube, createUnit);
        var root = new Grid { RowDefinitions = new("38,40") };
        Grid.SetRow(_tools, 1); root.Children.Add(first); root.Children.Add(_tools); Child = root;
        Refresh();
    }

    internal void BindProject(LeftProjectPanel commands)
    {
        commands.OpenSceneAsync = _scene.OpenAsync;
        _tools.BindProject(commands);
    }
    internal void BindProjectGraphics(LeftProjectPanel commands, Action<SymbolDocumentKind, string> createSymbol,
        Action<int> navigate) => _tools.BindProjectGraphics(commands, createSymbol, navigate);
    internal void BindWorldEntity(Action open, Action close, Action<int> navigate) => _tools.BindWorldEntity(open, close, navigate);
    internal void SetWorldEntityContent(Control? content) => _tools.SetWorldEntityContent(content);
    internal void SetWorldEntityActive(bool active) => _tools.SetWorldEntityActive(active);
    internal void BindSimulationLab(Action open, Action close, Action<int> navigate) => _tools.BindSimulationLab(open, close, navigate);
    internal void SetSimulationLabContent(Control? content) => _tools.SetSimulationLabContent(content);
    internal void SetSimulationLabActive(bool active) => _tools.SetSimulationLabActive(active);
    internal void BindWorkflow(Action open, Action close, Action<int> navigate) => _tools.BindWorkflow(open, close, navigate);
    internal void SetWorkflowContent(Control? content) => _tools.SetWorkflowContent(content);
    internal void SetWorkflowActive(bool active) => _tools.SetWorkflowActive(active);
    internal void SetToolsContent(Control content) => _tools.SetToolsContent(content);
    public void Refresh() { _pages.Refresh(); _tools.Refresh(); }
}