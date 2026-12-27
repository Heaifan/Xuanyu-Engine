using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightRepresentationEditor
{
    private void BuildRows()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch;
        Margin = new Thickness(0);
        Spacing = 0;
        var body = FormBody();
        var apply = new Button { Content = "应用尺寸" };
        apply.Click += (_, _) => ApplySize();
        body.Children.Add(Field("表现形式", _choice));
        body.Children.Add(Field("单位图标", _icon));
        _style.Children.Add(Field("尺寸模式", _mode));
        _style.Children.Add(Field(_sizeLabel, _size));
        _style.Children.Add(Field("", apply));
        body.Children.Add(_style);
        StyleHint(_error);
        body.Children.Add(_error);
        Children.Add(EditorInspectorStyles.GroupStack(body, CreateAdvanced(), CreateAnimationControl()));
    }

    internal static StackPanel FormBody() => new() { Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs), Spacing = EditorSpacing.InspectorRowGap };

    internal static void StyleHint(TextBlock text)
    {
        text.FontFamily = EditorFontStyles.Ui;
        text.FontSize = EditorFontStyles.Caption;
        text.Foreground = EditorTheme.TextSub;
        text.TextWrapping = TextWrapping.Wrap;
    }

    internal static Grid Field(string title, Control input) => Field(new TextBlock { Text = title }, input);

    private static Grid Field(TextBlock label, Control input)
    {
        var row = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = EditorSpacing.InspectorLabelControlGap,
            Height = input is Button or TextBox or ComboBox ? 30 : 27 };
        label.Width = EditorSpacing.InspectorLabelWidth;
        label.FontFamily = EditorFontStyles.Ui;
        label.FontSize = EditorFontStyles.Caption;
        label.Foreground = EditorTheme.TextSub;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.TextTrimming = TextTrimming.CharacterEllipsis;
        StyleInput(input);
        Grid.SetColumn(input, 1);
        row.Children.Add(label);
        row.Children.Add(input);
        return row;
    }

    private static void StyleInput(Control input)
    {
        input.Height = input is Button or TextBox or ComboBox ? EditorControlStyles.Height : 25;
        input.MinHeight = 0;
        input.MinWidth = 0;
        input.HorizontalAlignment = HorizontalAlignment.Stretch;
        input.VerticalAlignment = VerticalAlignment.Center;
        if (input is ComboBox combo)
        {
            EditorSelectionStyles.ApplyCombo(combo);
        }
        else if (input is TextBox text)
        {
            text.FontSize = EditorControlStyles.FontSize; text.Padding = EditorControlStyles.Padding;
            text.Background = EditorTheme.InputBg; text.Foreground = EditorTheme.TextMain;
            text.BorderBrush = EditorTheme.Border; text.BorderThickness = new Thickness(1);
            text.CornerRadius = EditorControlStyles.Radius;
            text.TextAlignment = TextAlignment.Right;
            text.VerticalContentAlignment = VerticalAlignment.Center;
        }
        else if (input is Button button)
        {
            EditorControlStyles.ApplyButton(button);
            button.Background = EditorTheme.TabIdle; button.Foreground = EditorTheme.TextMain;
            button.BorderBrush = EditorTheme.Border;
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        }
    }
}
