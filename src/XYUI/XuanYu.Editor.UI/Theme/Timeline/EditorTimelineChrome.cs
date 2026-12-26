using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorTimelineChrome
{
    public const double TrackWidth = 250, TrackHeight = 28, ToolbarHeight = 34, ButtonSize = 28;
    public const string PlayGlyph = EditorIconPaths.Play, PauseGlyph = EditorIconPaths.Pause;
    public const string StopGlyph = EditorIconPaths.Stop, NextStepGlyph = EditorIconPaths.Step;
    public const string PreviousStepGlyph = "M13 2L5 8L13 14Z M2 2H4V14H2Z";
    public const string FirstGlyph = "M1 2H3V14H1Z M9 3L4 8L9 13Z M15 3L10 8L15 13Z", LastGlyph = "M13 2H15V14H13Z M1 3L6 8L1 13Z M7 3L12 8L7 13Z";
    public const string PreviousKeyGlyph = "M8 2L2 8L8 14L9.5 12.5L5 8L9.5 3.5Z M12 4L16 8L12 12L8 8Z";
    public const string NextKeyGlyph = "M8 2L14 8L8 14L6.5 12.5L11 8L6.5 3.5Z M4 4L0 8L4 12L8 8Z";
    public const string ZoomOutGlyph = "M3 7H13V9H3Z", ZoomInGlyph = "M7 2H9V7H14V9H9V14H7V9H2V7H7Z";
    public const string FitGlyph = "M2 2H6V4H4V6H2Z M10 2H14V6H12V4H10Z M2 10H4V12H6V14H2Z M12 10H14V14H10V12H12Z";
    public static StackPanel Commands() => new()
    {
        Orientation = Orientation.Horizontal, Spacing = 4,
        VerticalAlignment = VerticalAlignment.Center
    };

    public static Control Toolbar(Panel leading, Panel transport, Panel trailing, Button fold)
    {
        var grid = new Grid { ColumnDefinitions = new("*,Auto,*"), ColumnSpacing = 8, Height = ToolbarHeight,
            Background = EditorTheme.PanelHeaderBg, ClipToBounds = true };
        var right = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 4 };
        grid.Children.Add(ScrollTools(leading, HorizontalAlignment.Left));
        Grid.SetColumn(transport, 1); grid.Children.Add(transport);
        right.Children.Add(ScrollTools(trailing, HorizontalAlignment.Right));
        Grid.SetColumn(fold, 1); right.Children.Add(fold);
        Grid.SetColumn(right, 2); grid.Children.Add(right);
        return grid;
    }

    private static ScrollViewer ScrollTools(Panel tools, HorizontalAlignment alignment) => new()
    {
        Content = tools, HorizontalContentAlignment = alignment,
        VerticalContentAlignment = VerticalAlignment.Center,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
    };

    public static Grid TransportSlot(params Button[] buttons)
    {
        var slot = new Grid { Width = ButtonSize, Height = ButtonSize };
        foreach (var button in buttons) slot.Children.Add(button);
        return slot;
    }

    public static void Icon(Button button, string label, Geometry geometry)
    {
        TopToolRow.StyleButton(button);
        button.Width = button.MinWidth = ButtonSize;
        button.Height = button.MinHeight = ButtonSize;
        button.Padding = new Thickness(0);
        if (button.Content is PathIcon icon) icon.Data = geometry;
        else button.Content = new PathIcon { Data = geometry, Width = 14, Height = 14 };
        EditorToolStyles.TrackGlyph(button);
        ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
    }

    public static void StrokeIcon(Button button, string label, string path)
    {
        TopToolRow.StyleButton(button);
        button.Width = button.MinWidth = ButtonSize;
        button.Height = button.MinHeight = ButtonSize;
        button.Padding = new Thickness(0);
        button.Content = EditorIconGlyphs.Create(path, 14, button.Foreground);
        EditorToolStyles.TrackGlyph(button);
        ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
    }

    public static Button Button(string label, string geometry, Action execute)
    {
        var button = new Button();
        Icon(button, label, EditorSvgGeometry.Parse(geometry));
        button.Click += (_, _) => execute();
        return button;
    }

    public static string FoldGlyph(bool folded) => folded ? "M2 5L8 10L14 5L14 7L8 12L2 7Z" : "M2 11L8 6L14 11L14 9L8 4L2 9Z";
}