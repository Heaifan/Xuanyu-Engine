using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow : Border
{
    private readonly Workbench _wb;
    private readonly StackPanel _project = MakePanel(), _world = MakePanel(),
        _terrain = MakePanel(), _simulation = MakePanel(), _tools = MakePanel();

    public TopToolRow(Workbench wb, SceneFileCommands scene, SimulationMenu simulation,
        Action createCube, Action? createUnit = null)
    {
        _wb = wb;
        Background = EditorTheme.PanelHeaderBg;
        BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(0, 1, 0, 0);
        Padding = new Thickness(8, 2);
        BuildProject(scene); BuildWorld(createCube, createUnit); BuildTerrain();
        BuildSimulation(simulation); BuildTools();
        var panels = new Grid();
        foreach (var panel in new[] { _project, _world, _terrain, _simulation, _tools })
            panels.Children.Add(panel);
        Child = new ScrollViewer
        {
            Content = panels, ClipToBounds = true,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
    }

    public void Refresh()
    {
        _project.IsVisible = _wb.CurrentId == PageId.Project;
        _world.IsVisible = _wb.CurrentId == PageId.World;
        _terrain.IsVisible = _wb.CurrentId == PageId.Terrain;
        _simulation.IsVisible = _wb.CurrentId == PageId.Simulation;
        _tools.IsVisible = _wb.CurrentId == PageId.Tools;
        RefreshTerrain(); RefreshWorkspaces();
    }

    internal void SetToolsContent(Control content) { _tools.Children.Clear(); _tools.Children.Add(content); }
    private static StackPanel MakePanel() => new() { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };

    private static Button Add(StackPanel panel, string label, Action? action = null)
    {
        var button = new Button();
        ConfigureCompactTool(button, label);
        if (action is not null) button.Click += (_, _) => action();
        panel.Children.Add(button);
        return button;
    }

    internal static void StyleButton(Button button)
    {
        EditorControlStyles.ApplyButton(button);
        button.Focusable = false;
        button.Resources["ButtonBackgroundDisabled"] = Brushes.Transparent;
        button.Resources["ButtonBorderBrushDisabled"] = Brushes.Transparent;
        button.Resources["ButtonForegroundDisabled"] = EditorTheme.TextMuted;
        Paint(button, false);
    }
    private static void AddUnavailable(StackPanel panel, params string[] labels) { foreach (string label in labels) Add(panel, label).IsVisible = false; }
    private static void Divide(StackPanel panel) => panel.Children.Add(new Border { Width = 1, Height = 28, Background = EditorTheme.Border, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0) });

    internal static void Paint(Button button, bool active)
    {
        button.Background = active ? EditorTheme.AccentSoft : EditorTheme.TabIdle;
        button.Foreground = active ? EditorTheme.Accent : EditorTheme.TextMain;
        button.BorderBrush = active ? EditorTheme.Accent : EditorTheme.Border;
        button.Resources["ButtonBackgroundPointerOver"] = active ? EditorTheme.AccentSoft : EditorTheme.Hover;
        button.Resources["ButtonForegroundPointerOver"] = button.Foreground;
        button.Resources["ButtonBorderBrushPointerOver"] = button.BorderBrush;
        if (!button.Classes.Contains("top-command")) return;
        var panel = (StackPanel)button.Content!;
        ((Path)panel.Children[0]).Stroke = button.Foreground;
        ((TextBlock)panel.Children[1]).Foreground = button.Foreground;
    }
}