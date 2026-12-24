using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class WorkspacePanelHeader
{
    public static TextBlock CreateLabel(string text) => new()
    {
        Text = text,
        FontFamily = EditorFontStyles.Ui,
        FontSize = EditorFontStyles.Caption,
        Foreground = EditorTheme.TextSub,
        VerticalAlignment = VerticalAlignment.Center
    };

    public static Border Create(string text) => Create(CreateLabel(text));

    public static Border Create(TextBlock label)
    {
        label.FontFamily = EditorFontStyles.Ui;
        label.FontSize = EditorControlStyles.FontSize;
        label.FontWeight = FontWeight.SemiBold;
        label.Foreground = EditorTheme.TextMain;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.TextTrimming = TextTrimming.CharacterEllipsis;
        return new Border
        {
            Height = EditorContainerStyles.HeaderHeight,
            Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(8, 0),
            Child = label
        };
    }
}