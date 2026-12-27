using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

public static class EditorInspectorStyles
{
    public static double GroupGap => EditorSpacing.InspectorGroupGap;
    public const double HeaderHeight = EditorContainerStyles.HeaderHeight;

    public static StackPanel CreateBody() => new()
    { Spacing = 0, HorizontalAlignment = HorizontalAlignment.Stretch };

    public static StackPanel GroupStack(params Control[] children)
    {
        var stack = new StackPanel { Spacing = GroupGap, HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var child in children)
        {
            if (child is Right.RightPropertyGroup group)
                group.Margin = new Thickness(EditorSpacing.InspectorPadding, 0);
            stack.Children.Add(child);
        }
        return stack;
    }

    public static ScrollViewer Scroll(Control body) => new()
    {
        Content = body, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto
    };

    public static Border Empty(string text = "未选中对象") => new()
    {
        Height = 40, Padding = new Thickness(4, 0),
        Child = new TextBlock { Text = text, FontFamily = EditorFontStyles.Ui,
            FontSize = EditorFontStyles.Secondary, Foreground = EditorTheme.TextMuted,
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
        arrow.Content = factory?.Invoke(key, 12) ?? EditorSelectionGlyphs.CreateChevronIcon(expanded);
    }

    internal static Button Heading(string title, bool expanded)
    {
        var arrow = Arrow(); SetArrow(arrow, expanded);
        return Heading(title, arrow);
    }

    internal static Button Heading(string title, ContentControl arrow)
    {
        var caption = new TextBlock { Text = title, FontFamily = EditorFontStyles.Ui,
            FontSize = EditorControlStyles.FontSize, Foreground = EditorTheme.TextMain,
            FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis };
        var heading = new Grid { ColumnDefinitions = new("14,*"), ColumnSpacing = EditorSpacing.Xs,
            HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(caption, 1); heading.Children.Add(arrow); heading.Children.Add(caption);
        var button = new Button { Content = heading };
        EditorContainerLayout.ConfigureFoldHeader(button);
        button.Height = button.MinHeight = 26;
        return button;
    }
}
