using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal static class XylWorkspaceVisuals
{
    internal static (IBrush Accent, IBrush Header, IBrush Border) Math(XylMathNodeKind kind)
    {
        var colors = XylMathNodePalette.For(kind);
        return (colors.Accent, colors.Header, EditorTheme.Border);
    }

    internal static Control Pane(string title, string icon, Control body,
        (IBrush Accent, IBrush Header, IBrush Border) colors, Control? action = null)
    {
        var panel = new Grid { RowDefinitions = new("Auto,*"), ClipToBounds = true };
        panel.Children.Add(Header(title, icon, colors, action));
        Grid.SetRow(body, 1); panel.Children.Add(body);
        return new Border { Child = panel, Background = EditorTheme.PanelBg, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, ClipToBounds = true };
    }

    internal static Control Header(string title, string icon,
        (IBrush Accent, IBrush Header, IBrush Border) colors, Control? action = null)
    {
        var grid = new Grid { ColumnDefinitions = new("18,*,Auto"), ColumnSpacing = 7, Margin = new Thickness(8, 4) };
        Put(grid, LeftSvgIcon.Create(icon, 16), 0);
        Put(grid, new TextBlock { Text = title, Foreground = EditorTheme.TextMain, FontSize = 13,
            FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center }, 1);
        if (action is not null) Put(grid, action, 2);
        return new Border { Background = EditorTheme.PanelHeaderBg, Child = grid, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(0, 0, 0, 1) };
    }

    internal static Control SourceFrame(Control source, (IBrush Accent, IBrush Header, IBrush Border) colors)
    {
        var grid = new Grid { RowDefinitions = new("0,*"), ClipToBounds = true };
        grid.Children.Add(new Border { Background = EditorTheme.Border });
        Grid.SetRow(source, 1); grid.Children.Add(source);
        return new Border { Child = grid, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius, ClipToBounds = true };
    }

    private static void Put(Grid grid, Control child, int column)
    { Grid.SetColumn(child, column); grid.Children.Add(child); }
}