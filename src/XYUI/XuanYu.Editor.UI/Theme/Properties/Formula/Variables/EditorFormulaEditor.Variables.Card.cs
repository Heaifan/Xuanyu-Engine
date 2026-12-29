using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Button BuildVariableCard(string name, VariableSelection selection)
    {
        string type = TypeOf(name);
        bool available = type is "数值" or "布尔";
        var frame = new Border
        {
            Background = EditorTheme.PanelBg,
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.RadiusCompact,
            Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Xs)
        };
        var columns = new Grid { ColumnDefinitions = new("*,56,72"), ColumnSpacing = EditorSpacing.Sm };
        EditorPropertyChoices.Place(columns, new TextBlock
        {
            Text = name,
            Foreground = EditorTheme.TextMain,
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        }, 0);

        var typeBadge = new Border
        {
            Background = available ? EditorTheme.AccentSoft : EditorTheme.PanelHeaderBg,
            CornerRadius = EditorControlStyles.RadiusCompact,
            Padding = new Thickness(EditorSpacing.Xs, EditorSpacing.Micro),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = type,
                Foreground = available ? EditorButtonPalette.SelectedForeground : EditorTheme.TextSub,
                FontSize = EditorFontStyles.Caption,
                FontWeight = FontWeight.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            }
        };
        EditorPropertyChoices.Place(columns, typeBadge, 1);
        EditorPropertyChoices.Place(columns, new TextBlock
        {
            Text = ValueOf(name),
            Foreground = available ? EditorTheme.TextMain : EditorTheme.TextSub,
            FontFamily = EditorFontStyles.Code,
            FontSize = EditorFontStyles.Caption,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Right,
            TextTrimming = TextTrimming.CharacterEllipsis
        }, 2);

        frame.Child = columns;
        var button = new Button
        {
            Content = frame,
            Padding = new Thickness(0),
            Height = 44,
            MinHeight = 44,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Focusable = true,
            IsTabStop = true,
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(0)
        };
        WireVariableCard(button, frame, name, selection);
        return button;
    }
}
