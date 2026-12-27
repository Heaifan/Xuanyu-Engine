using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow : Border
{
    internal const int RowHeight = 44;
    private readonly Workbench _wb;
    private readonly StackPanel _project = MakePanel(), _world = MakePanel(),
        _terrain = MakePanel(), _simulation = MakePanel(), _tools = MakePanel();
    private readonly StackPanel _globalSimulation = MakePanel();
    private readonly Grid _simulationEntryGrid = new()
    {
        ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = EditorSpacing.Xs
    };
    private readonly Border _simulationEntryHost = new()
    {
        Width = 176, Height = 36, Padding = new Thickness(4, 0),
        VerticalAlignment = VerticalAlignment.Center, ClipToBounds = true
    };

    public TopToolRow(Workbench wb, SceneFileCommands scene, SimulationMenu simulation)
    {
        _wb = wb;
        Background = EditorTheme.PanelHeaderBg;
        BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(0);
        Height = RowHeight;
        ClipToBounds = true;
        Padding = new Thickness(8, EditorSpacing.Xs);
        BuildProject(scene); BuildWorld(); BuildTerrain();
        BuildSimulation(simulation); BuildTools();
        _simulationEntryHost.Child = _simulationEntryGrid;
        _simulation.Children.Insert(0, _simulationEntryHost);
        var panels = new Grid { ClipToBounds = true };
        foreach (var panel in new[] { _project, _world, _terrain, _simulation, _tools, _worldEntityTools, _simulationLabTools, _workflowTools })
            panels.Children.Add(panel);
        var scroll = new ScrollViewer
        {
            Content = panels, ClipToBounds = true,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        var strip = CreateScrollableStrip(scroll);
        var row = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = EditorSpacing.Md, Children = { strip } };
        Grid.SetColumn(_globalSimulation, 1);
        row.Children.Add(_globalSimulation); Child = row;
        wb.Project.Changed += RefreshSimulationTimeControls;
    }

    public void Refresh()
    {
        _project.IsVisible = _wb.CurrentId == PageId.Project;
        RefreshWorldEntityVisibility();
        _terrain.IsVisible = _wb.CurrentId == PageId.Terrain;
        RefreshSimulationLabVisibility();
        _tools.IsVisible = _wb.CurrentId == PageId.Tools;
        RefreshTerrain(); RefreshWorkspaces();
    }

    internal void SetToolsContent(Control content) { _tools.Children.Clear(); _tools.Children.Add(content); }
    private static StackPanel MakePanel() => new() { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs, VerticalAlignment = VerticalAlignment.Center };

    private static Button Add(StackPanel panel, string label, Action? action = null)
    {
        var button = new Button();
        ConfigureCompactTool(button, label, toolbar: true);
        if (action is not null) button.Click += (_, _) => action();
        panel.Children.Add(button);
        return button;
    }

    internal static void StyleButton(Button button) => EditorToolStyles.ApplyButton(button);
    private static void AddUnavailable(StackPanel panel, params string[] labels) { foreach (string label in labels) Add(panel, label).IsVisible = false; }
    private static void Divide(StackPanel panel)
    {
        var divider = EditorContainerLayout.ToolbarDivider();
        panel.Children.Add(divider);
    }

    internal static Border CreateWorkspaceEntryHost(Control content) => new()
    {
        Width = 176, Height = 36, Padding = new Thickness(4, 0),
        VerticalAlignment = VerticalAlignment.Center,
        ClipToBounds = true, Child = content
    };

    internal static void Paint(Button button, bool active) => EditorToolStyles.Paint(button, active);
}