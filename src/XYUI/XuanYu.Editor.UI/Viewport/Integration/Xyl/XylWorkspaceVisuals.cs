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

    internal static Button Command(string name, string icon, Action action, bool labeled = false, string? shortLabel = null)
    {
        var button = new Button();
        EditorToolStyles.Configure(button, name, icon, shortLabel, toolbar: true, iconOnly: !labeled);
        if (!labeled) button.Padding = new Thickness(0);
        button.VerticalAlignment = VerticalAlignment.Center;
        button.Click += (_, _) => action();
        return button;
    }

    internal static Button ModeButton(string name, Action action)
    {
        var button = new Button();
        string? path = name switch
        {
            "表格" => EditorIconPaths.TableView, "节点" => EditorIconPaths.NodeView,
            "GUI" => EditorIconPaths.GuiView, "双栏" => EditorIconPaths.SplitView,
            "源码" => EditorIconPaths.SourceView, "检查器" => EditorIconPaths.InspectorView,
            "预览" => EditorIconPaths.PreviewView, "网格" => EditorIconPaths.Grid,
            "吸附" => EditorIconPaths.Snap, "导航" => EditorIconPaths.NavigatorView,
            _ => null
        };
        if (path is not null) EditorToolStyles.Configure(button, name, path, toolbar: true);
        else { button.Content = name; TopToolRow.StyleButton(button); }
        button.Height = button.MinHeight = 36;
        button.VerticalAlignment = VerticalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.Click += (_, _) => action(); return button;
    }

    internal static XuanYu.Editor.UI.Right.RightPropertyGroup InspectorGroup(string title, params Control[] fields)
    {
        var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap,
            Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        foreach (var field in fields) body.Children.Add(field);
        var group = new XuanYu.Editor.UI.Right.RightPropertyGroup(title);
        group.AddControl(body); return group;
    }

    internal static Grid TableCells(string columns, double spacing = 2) =>
        new() { ColumnDefinitions = new(columns), ColumnSpacing = spacing };

    internal static TextBlock TableCaption(string text) => new() { Text = text,
        Margin = new Thickness(5, 3), Foreground = EditorTheme.TextMain,
        VerticalAlignment = VerticalAlignment.Center };

    private static void Put(Grid grid, Control child, int column)
    { Grid.SetColumn(child, column); grid.Children.Add(child); }
}