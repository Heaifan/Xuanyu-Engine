using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal static partial class XylWorkspaceVisuals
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
        var grid = new Grid { ColumnDefinitions = new("18,*,Auto"), ColumnSpacing = EditorSpacing.Md, Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Xs) };
        Put(grid, LeftSvgIcon.Create(icon, 16), 0);
        var caption = new TextBlock { Text = title, Foreground = EditorTheme.TextMain, FontSize = EditorFontStyles.Body,
            FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        ToolTip.SetTip(caption, title); Put(grid, caption, 1);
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

    internal static void ApplyEditorLayout(Grid grid, int mode, bool inspector, double rightWidth)
    {
        grid.Children[0].IsVisible = mode != 2;
        grid.Children[1].IsVisible = mode == 1;
        grid.Children[2].IsVisible = mode != 0;
        grid.Children[3].IsVisible = grid.Children[4].IsVisible = inspector;
        var columns = grid.ColumnDefinitions;
        columns[0].Width = mode == 2 ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        columns[1].Width = new GridLength(mode == 1 ? 6 : 0);
        columns[2].Width = mode == 0 ? new GridLength(0) : new GridLength(mode == 2 ? 1 : .65, GridUnitType.Star);
        columns[3].Width = new GridLength(inspector ? 6 : 0);
        columns[4].MinWidth = inspector ? 220 : 0;
        columns[4].Width = new GridLength(inspector ? rightWidth : 0);
    }

    internal static XuanYu.Editor.UI.Right.RightPropertyGroup InspectorGroup(string title, params Control[] fields)
    {
        var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap,
            Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        foreach (var field in fields) body.Children.Add(field);
        var group = new XuanYu.Editor.UI.Right.RightPropertyGroup(title);
        group.AddControl(body); return group;
    }

    internal static Grid TableCells(string columns, double spacing = EditorSpacing.Micro) =>
        new() { ColumnDefinitions = new(columns), ColumnSpacing = spacing };

    internal static TextBlock TableCaption(string text) => new() { Text = text,
        Margin = new Thickness(EditorSpacing.Sm, EditorSpacing.Xs), Foreground = EditorTheme.TextMain,
        VerticalAlignment = VerticalAlignment.Center };

    // Static semantic palettes reuse these mutable brushes across live theme changes.
    internal static IBrush ThemeBrush(string light, string dark)
    {
        var background = (SolidColorBrush)EditorTheme.PanelBg;
        var lightColor = Color.Parse(light); var darkColor = Color.Parse(dark);
        var brush = new SolidColorBrush(background.Color.R < 128 ? darkColor : lightColor);
        background.PropertyChanged += (_, e) =>
        {
            if (e.Property == SolidColorBrush.ColorProperty) brush.Color = background.Color.R < 128 ? darkColor : lightColor;
        };
        return brush;
    }

    private static void Put(Grid grid, Control child, int column)
    { Grid.SetColumn(child, column); grid.Children.Add(child); }
}