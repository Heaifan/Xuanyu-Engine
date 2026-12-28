using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private readonly ContentControl _windowActions = new() { HorizontalAlignment = HorizontalAlignment.Right };

    internal void SetWindowActions(Control actions) => _windowActions.Content = actions;

    private static TextBlock SectionLabel(string text) => new()
    {
        Text = text,
        FontFamily = EditorFontStyles.Ui,
        FontWeight = FontWeight.SemiBold,
        FontSize = EditorFontStyles.Caption,
        Foreground = EditorTheme.TextMain,
        VerticalAlignment = VerticalAlignment.Center
    };
}
