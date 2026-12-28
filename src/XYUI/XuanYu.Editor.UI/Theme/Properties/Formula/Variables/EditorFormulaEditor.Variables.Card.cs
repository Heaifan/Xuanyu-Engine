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
        var frame = new Border
        {
            Background = EditorTheme.PanelBg,
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.RadiusCompact,
            Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Xs)
        };
        var columns = new Grid { ColumnDefinitions = new("*,64,64"), ColumnSpacing = EditorSpacing.Sm };
        EditorPropertyChoices.Place(columns, new TextBlock
        {
            Text = name,
            Foreground = EditorTheme.TextMain,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        }, 0);
        EditorPropertyChoices.Place(columns, new TextBlock
        {
            Text = TypeOf(name),
            Foreground = EditorTheme.TextSub,
            VerticalAlignment = VerticalAlignment.Center
        }, 1);
        EditorPropertyChoices.Place(columns, new TextBlock
        {
            Text = ValueOf(name),
            Foreground = EditorTheme.TextSub,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Right
        }, 2);

        frame.Child = columns;
        var button = new Button
        {
            Content = frame,
            Padding = new Thickness(0),
            Height = 34,
            MinHeight = 34,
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
