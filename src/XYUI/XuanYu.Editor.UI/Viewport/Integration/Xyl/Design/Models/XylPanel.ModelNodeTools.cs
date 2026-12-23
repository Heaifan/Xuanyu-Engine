using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private Control BuildNodeTools(Border map)
    {
        var bar = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 4) };
        var edit = NodeToolGroup();
        edit.Children.Add(NodeCommand("输入", "添加输入参数", "M2 2 H10 V14 H2 Z M10 8 H15 M12.5 5.5 V10.5", () => Run(() => { RequireClean(); AddDefaultParameter(); })));
        edit.Children.Add(NodeCommand("输出", "添加输出表达式", "M6 2 H14 V14 H6 Z M1 8 H6 M3 5.5 V10.5", () => Run(() => { RequireClean(); AddDefaultOutput(); })));
        edit.Children.Add(NodeIcon("自动布局", "M1 2 H6 V6 H1 Z M1 10 H6 V14 H1 Z M10 6 H15 V10 H10 Z M6 4 H8 V12 H6 M8 8 H10", () =>
        { _nodePositions.Clear(); RefreshNodePreview(); _nodeCanvas.FitAll(); }));
        edit.Children.Add(EditorContainerLayout.Divider()); bar.Children.Add(edit);
        var view = NodeToolGroup();
        view.Children.Add(NodeIcon("适应视图 · Home", "M1 6 V1 H6 M10 1 H15 V6 M15 10 V15 H10 M6 15 H1 V10", _nodeCanvas.FitAll));
        view.Children.Add(EditorPropertyChoices.Button("1:1", "实际大小", _nodeCanvas.ResetZoom));
        view.Children.Add(NodeIcon("缩小", "M3 8 H13", () => _nodeCanvas.ZoomBy(1 / 1.2)));
        _nodeZoom.Width = 54; _nodeZoom.TextAlignment = TextAlignment.Center;
        view.Children.Add(_nodeZoom);
        view.Children.Add(NodeIcon("放大", "M3 8 H13 M8 3 V13", () => _nodeCanvas.ZoomBy(1.2)));
        view.Children.Add(EditorContainerLayout.Divider()); bar.Children.Add(view);
        var helpers = NodeToolGroup();
        helpers.Children.Add(NodeToggle("网格", "M1 1 H15 V15 H1 Z M1 6 H15 M1 10 H15 M6 1 V15 M10 1 V15", _nodeCanvas.ToggleGrid, () => _nodeCanvas.GridVisible));
        helpers.Children.Add(NodeToggle("网格吸附", "M2 2 V9 A6 6 0 0 0 14 9 V2 H10 V9 A2 2 0 0 1 6 9 V2 Z M2 5 H6 M10 5 H14", () => _snapNodes = !_snapNodes, () => _snapNodes));
        var navigation = NodeToggle("导航小窗", "M1 2 H15 V14 H1 Z M3 4 H8 V7 H3 Z M9 9 H13 V12 H9 Z", () => map.IsVisible = !map.IsVisible, () => map.IsVisible);
        map.PropertyChanged += (_, e) => { if (e.Property == Control.IsVisibleProperty) PaintNodeIcon(navigation, map.IsVisible); };
        helpers.Children.Add(navigation); bar.Children.Add(helpers);
        return new StackPanel { Children = { bar, new Border { Child = _previewTitle,
            Padding = new Thickness(8, 4), Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 1, 0, 1) } } };
    }
    private static StackPanel NodeToolGroup() => new() { Orientation = Orientation.Horizontal,
        Spacing = 3, Margin = new Thickness(0, 0, 10, 3), VerticalAlignment = VerticalAlignment.Center };
    private static Button NodeCommand(string label, string tip, string geometry, Action action)
    {
        var button = new Button(); TopToolRow.ConfigureCompactTool(button, label, geometry);
        ToolTip.SetTip(button, tip); button.Click += (_, _) => action(); return button;
    }
    private static Button NodeIcon(string tip, string geometry, Action action)
    {
        var button = EditorPropertyChoices.Button("", tip, action);
        button.Width = 28; button.Padding = new Thickness(4, 0);
        var icon = new Path { Data = StreamGeometry.Parse(geometry), Width = 16, Height = 16,
            StrokeThickness = 1.3, Stretch = Stretch.Uniform,
            Fill = Brushes.Transparent, IsHitTestVisible = false };
        icon.Bind(Path.StrokeProperty, new Avalonia.Data.Binding(nameof(Button.Foreground)) { Source = button });
        button.Content = icon;
        Avalonia.Automation.AutomationProperties.SetName(button, tip); return button;
    }
    private static Button NodeToggle(string tip, string geometry, Action action, Func<bool> active)
    {
        var button = NodeIcon(tip, geometry, action);
        button.Click += (_, _) => PaintNodeIcon(button, active());
        PaintNodeIcon(button, active()); return button;
    }
    private static void PaintNodeIcon(Button button, bool active)
    {
        TopToolRow.Paint(button, active);
    }
}