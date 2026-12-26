using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorCodeStyles
{
    public const double LineHeight = 20;
    public const double FontSize = EditorFontStyles.Body;
    public static readonly FontFamily Font = new("Consolas, Cascadia Mono, DejaVu Sans Mono, Microsoft YaHei, Noto Sans CJK SC");

    public static Control Footer(TextBlock feedback, TextBlock position)
    {
        feedback.TextWrapping = TextWrapping.Wrap;
        feedback.FontFamily = position.FontFamily = EditorFontStyles.Ui;
        feedback.FontSize = position.FontSize = EditorFontStyles.Caption;
        position.TextWrapping = TextWrapping.Wrap;
        var grid = new WrapPanel { Orientation = Orientation.Horizontal };
        feedback.Margin = new Thickness(0, 0, 8, 0);
        position.Foreground = EditorTheme.TextSub;
        grid.Children.Add(feedback); grid.Children.Add(position);
        return new Border { Child = grid, Background = EditorTheme.PanelHeaderBg, MinHeight = 24,
            Padding = new Thickness(6,2), BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,0) };
    }


    internal static WrapPanel Toolbar() => new() { Orientation = Orientation.Horizontal, Background = EditorTheme.PanelHeaderBg };

    internal static Button Icon(string tip, string geometry, Action? action)
    {
        var button = new Button();
        EditorToolStyles.Configure(button, tip, geometry, toolbar: true, iconOnly: true);
        if (action is not null) button.Click += (_, _) => action();
        return button;
    }

    internal static void ApplyIcon(Button button, string tip, string geometry)
    {
        button.Content = EditorIconGlyphs.Create(geometry, 16, EditorTheme.TextSub);
        TopToolRow.StyleButton(button); button.Width = button.MinWidth = 28; button.Height = 28; button.Padding = new Thickness(4,0);
        ToolTip.SetTip(button, tip); Avalonia.Automation.AutomationProperties.SetName(button, tip);
    }
}
