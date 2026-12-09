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
        return new Border { Child = panel, Background = EditorTheme.PanelBg, BorderBrush = colors.Border,
            BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, ClipToBounds = true };
    }

    internal static Control Header(string title, string icon,
        (IBrush Accent, IBrush Header, IBrush Border) colors, Control? action = null)
    {
        var grid = new Grid { ColumnDefinitions = new("4,18,*,Auto"), ColumnSpacing = 7, Margin = new Thickness(8, 4) };
        grid.Children.Add(new Border { Background = colors.Accent, Width = 3, Height = 16,
            CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Center });
        Put(grid, LeftSvgIcon.Create(icon, 16), 1);
        Put(grid, new TextBlock { Text = title, Foreground = colors.Accent, FontSize = 13,
            FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center }, 2);
        if (action is not null) Put(grid, action, 3);
        return new Border { Background = colors.Header, Child = grid, BorderBrush = colors.Border,
            BorderThickness = new Thickness(0, 0, 0, 1) };
    }

    internal static Control SourceFrame(Control source, (IBrush Accent, IBrush Header, IBrush Border) colors)
    {
        var grid = new Grid { RowDefinitions = new("3,*"), ClipToBounds = true };
        grid.Children.Add(new Border { Background = colors.Accent });
        Grid.SetRow(source, 1); grid.Children.Add(source);
        return new Border { Child = grid, BorderBrush = colors.Border, BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius, ClipToBounds = true };
    }

    private static void Put(Grid grid, Control child, int column)
    { Grid.SetColumn(child, column); grid.Children.Add(child); }
}