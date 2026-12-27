using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private Border BuildNavigator(EditorCanvasNavigator navigator)
    {
        var map = new Border { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(EditorSpacing.Md), Background = EditorTheme.PanelBg, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, ClipToBounds = true };
        var title = new Grid { ColumnDefinitions = new("*,Auto,Auto"), ColumnSpacing = EditorSpacing.Xs };
        var label = Label("导航"); label.VerticalAlignment = VerticalAlignment.Center;
        Place(title, label, 0, 0);
        var collapse = NodeIcon("折叠 / 展开导航", EditorIconPaths.Minus, () => navigator.IsVisible = !navigator.IsVisible);
        var close = NodeIcon("隐藏导航", EditorIconPaths.Close, () => map.IsVisible = false);
        foreach (var button in new[] { collapse, close }) button.Width = button.Height = 24;
        Place(title, collapse, 0, 1); Place(title, close, 0, 2);
        var header = new Border { Child = title, Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro), Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 0, 0, 1) };
        navigator.Margin = new Thickness(EditorSpacing.Xs);
        map.Child = new StackPanel { Children = { header, navigator } };
        return map;
    }
}