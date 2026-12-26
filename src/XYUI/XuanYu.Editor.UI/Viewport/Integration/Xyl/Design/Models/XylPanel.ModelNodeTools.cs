using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private Control BuildNodeTools(Border map)
    {
        var bar = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 4) };
        var edit = NodeToolGroup();
        edit.Children.Add(NodeCommand("输入", "添加输入参数", EditorIconPaths.AddInput, () => Run(() => { RequireClean(); AddDefaultParameter(); })));
        edit.Children.Add(NodeCommand("输出", "添加输出表达式", EditorIconPaths.AddOutput, () => Run(() => { RequireClean(); AddDefaultOutput(); })));
        edit.Children.Add(NodeIcon("自动布局", "M1 2 H6 V6 H1 Z M1 10 H6 V14 H1 Z M10 6 H15 V10 H10 Z M6 4 H8 V12 H6 M8 8 H10", () =>
        { _nodePositions.Clear(); RefreshNodePreview(); _nodeCanvas.FitAll(); }));
        edit.Children.Add(EditorContainerLayout.Divider()); bar.Children.Add(edit);
        var view = NodeToolGroup();
        view.Children.Add(NodeIcon("适应视图 · Home", "M1 6 V1 H6 M10 1 H15 V6 M15 10 V15 H10 M6 15 H1 V10", _nodeCanvas.FitAll));
        var actualSize = EditorPropertyChoices.Button("1:1", "实际大小", _nodeCanvas.ResetZoom);
        actualSize.Height = actualSize.MinHeight = 28; view.Children.Add(actualSize);
        view.Children.Add(NodeIcon("缩小", EditorIconPaths.Minus, () => _nodeCanvas.ZoomBy(1 / 1.2)));
        _nodeZoom.Width = 54; _nodeZoom.TextAlignment = TextAlignment.Center;
        view.Children.Add(_nodeZoom);
        view.Children.Add(NodeIcon("放大", EditorIconPaths.Add, () => _nodeCanvas.ZoomBy(1.2)));
        view.Children.Add(EditorContainerLayout.Divider()); bar.Children.Add(view);
        var helpers = NodeToolGroup();
        helpers.Children.Add(NodeToggle("网格", EditorIconPaths.Grid, _nodeCanvas.ToggleGrid, () => _nodeCanvas.GridVisible));
        helpers.Children.Add(NodeToggle("网格吸附", EditorIconPaths.Snap, () => _snapNodes = !_snapNodes, () => _snapNodes));
        var navigation = NodeToggle("导航小窗", "M1 2 H15 V14 H1 Z M3 4 H8 V7 H3 Z M9 9 H13 V12 H9 Z", () => map.IsVisible = !map.IsVisible, () => map.IsVisible);
        map.PropertyChanged += (_, e) => { if (e.Property == Control.IsVisibleProperty) PaintNodeIcon(navigation, map.IsVisible); };
        helpers.Children.Add(navigation); bar.Children.Add(helpers);
        return new StackPanel { Children = { bar, new Border { Child = _previewTitle,
            Padding = new Thickness(8, 4), Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 1, 0, 1) } } };
    }
    private static StackPanel NodeToolGroup() => new() { Orientation = Orientation.Horizontal,
        Spacing = EditorSpacing.Xs, Margin = new Thickness(0, 0, EditorSpacing.Xs, EditorSpacing.Xs), VerticalAlignment = VerticalAlignment.Center };
    private static Button NodeCommand(string label, string tip, string geometry, Action action)
    {
        var button = new Button(); TopToolRow.ConfigureCompactTool(button, label, geometry);
        ToolTip.SetTip(button, tip); button.Click += (_, _) => action(); return button;
    }
    private static Button NodeIcon(string tip, string geometry, Action action)
    {
        var button = EditorPropertyChoices.Button("", tip, action);
        button.Width = button.Height = button.MinHeight = 28; button.Padding = new Thickness(4, 0);
        var icon = EditorIconGlyphs.Create(geometry, 16, button.Foreground);
        button.Content = icon;
        EditorToolStyles.TrackGlyph(button);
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