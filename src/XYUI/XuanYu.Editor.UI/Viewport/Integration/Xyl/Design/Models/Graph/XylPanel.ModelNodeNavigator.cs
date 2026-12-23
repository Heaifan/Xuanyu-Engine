using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private Border BuildNavigator(EditorCanvasNavigator navigator)
    {
        var map = new Border { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(8), Background = EditorTheme.PanelBg, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, ClipToBounds = true };
        var title = new Grid { ColumnDefinitions = new("*,Auto,Auto"), ColumnSpacing = 3 };
        var label = Label("导航"); label.VerticalAlignment = VerticalAlignment.Center;
        Place(title, label, 0, 0);
        var collapse = NodeIcon("折叠 / 展开导航", "M3 8 H13", () => navigator.IsVisible = !navigator.IsVisible);
        var close = NodeIcon("隐藏导航", "M4 4 L12 12 M12 4 L4 12", () => map.IsVisible = false);
        foreach (var button in new[] { collapse, close }) button.Width = button.Height = 24;
        Place(title, collapse, 0, 1); Place(title, close, 0, 2);
        var header = new Border { Child = title, Padding = new Thickness(6, 2), Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 0, 0, 1) };
        navigator.Margin = new Thickness(4);
        map.Child = new StackPanel { Children = { header, navigator } };
        return map;
    }
}