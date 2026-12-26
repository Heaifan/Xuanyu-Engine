using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorNumericInput
{
    internal static Control Wrap(TextBox input, Action<double> adjust, string unit = "", Action? commit = null)
    {
        input.Height = EditorControlStyles.Height - 2;
        input.MinHeight = 0;
        input.MinWidth = 0;
        input.FontFamily = EditorFontStyles.Ui;
        input.FontSize = EditorControlStyles.FontSize;
        input.Padding = new Thickness(EditorSpacing.Xs, 0);
        input.TextAlignment = TextAlignment.Right;
        input.Background = Brushes.Transparent;
        input.BorderThickness = new Thickness(0);
        var frame = CreateFrame(input, unit, () => Step(-1), () => Step(1));
        EditorNumericGesture.Attach(input, adjust, commit);
        return frame;

        void Step(double direction) { adjust(direction); commit?.Invoke(); }
    }

    internal static Border CreateFrame(Control value, string unit, Action decrease, Action increase)
    {
        var content = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("24,*,Auto,24"),
            Height = EditorControlStyles.Height - 2
        };
        var minus = CreateStepButton(EditorIconPaths.Minus, decrease);
        var plus = CreateStepButton(EditorIconPaths.Add, increase);
        Grid.SetColumn(value, 1);
        content.Children.Add(minus);
        content.Children.Add(value);
        if (unit.Length != 0)
        {
            var suffix = new TextBlock
            {
                Text = unit, FontFamily = EditorFontStyles.Ui,
                FontSize = EditorFontStyles.Caption, Foreground = EditorTheme.TextSub,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(EditorSpacing.Xs, 0)
            };
            Grid.SetColumn(suffix, 2);
            content.Children.Add(suffix);
        }
        Grid.SetColumn(plus, 3);
        content.Children.Add(plus);
        return new Border
        {
            Height = EditorControlStyles.Height,
            Background = EditorTheme.InputBg,
            BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius,
            ClipToBounds = true,
            Child = content
        };
    }

    internal static Button CreateStepButton(string caption, Action click)
    {
        var button = new Button { Content = EditorIconGlyphs.Create(caption, 12, EditorTheme.TextSub) };
        EditorControlStyles.ApplyButton(button);
        button.Width = 20;
        button.Height = EditorControlStyles.Height - 6;
        button.MinHeight = EditorControlStyles.Height - 6;
        button.MinWidth = 0;
        button.Margin = new Thickness(2, 0);
        button.Padding = new Thickness(0);
        button.CornerRadius = new CornerRadius(3);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.Focusable = false;
        EditorToolStyles.TrackGlyph(button);
        button.Click += (_, _) => click();
        return button;
    }
}
