using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private static TextBlock SectionLabel(string text) => new()
    {
        Text = text,
        FontFamily = EditorFontStyles.Ui,
        FontWeight = FontWeight.SemiBold,
        FontSize = EditorFontStyles.Secondary,
        Foreground = EditorTheme.TextMain,
        VerticalAlignment = VerticalAlignment.Center
    };
}
