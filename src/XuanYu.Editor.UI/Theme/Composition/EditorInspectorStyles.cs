using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

public static class EditorInspectorStyles
{
    public const double GroupGap = 2, HeaderHeight = 22;

    public static StackPanel CreateBody() => new()
    { Spacing = GroupGap, HorizontalAlignment = HorizontalAlignment.Stretch };

    public static ScrollViewer Scroll(Control body) => new()
    {
        Content = body, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto
    };

    public static Border Empty(string text = "未选中对象") => new()
    {
        Height = 40, Padding = new Thickness(4, 0),
        Child = new TextBlock { Text = text, FontSize = 12, Foreground = EditorTheme.TextMuted,
            TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis }
    };

    internal static ContentControl Arrow() => new()
    { Width = 14, Height = 14, VerticalAlignment = VerticalAlignment.Center,
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center };

    internal static void SetArrow(ContentControl arrow, bool expanded,
        Func<string, int, Control>? factory = null)
    {
        string key = expanded ? "Controls/chevron-down" : "Controls/chevron-right";
        arrow.Content = factory?.Invoke(key, 12) ?? LeftSvgIcon.Create(key, 12);
    }

    internal static Button Heading(string title, bool expanded)
    {
        var arrow = Arrow(); SetArrow(arrow, expanded);
        return Heading(title, arrow);
    }

    internal static Button Heading(string title, ContentControl arrow)
    {
        var caption = new TextBlock { Text = title, FontSize = 12,
            FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis };
        var heading = new Grid { ColumnDefinitions = new("14,*"), ColumnSpacing = 4,
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(caption, 1); heading.Children.Add(arrow); heading.Children.Add(caption);
        return new Button
        {
            Height = HeaderHeight, MinHeight = 0, Padding = new Thickness(8, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
            Background = EditorTheme.PanelHeaderBg, Foreground = EditorTheme.TextMain,
            BorderThickness = new Thickness(0), CornerRadius = new CornerRadius(0), Content = heading
        };
    }
}