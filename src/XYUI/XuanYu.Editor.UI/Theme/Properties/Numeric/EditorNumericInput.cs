using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorNumericInput
{
    internal static Control Wrap(TextBox input, Action<double> adjust, string unit = "", Action? commit = null)
    {
        input.Height = input.MinHeight = EditorControlStyles.Height;
        input.MinWidth = 0;
        input.FontFamily = EditorFontStyles.Ui;
        input.FontSize = EditorControlStyles.FontSize;
        input.Padding = EditorControlStyles.Padding;
        input.TextAlignment = TextAlignment.Right;
        var row = new Grid { ColumnDefinitions = new("18,*,Auto,18"), Height = EditorControlStyles.Height };
        row.Children.Add(CreateStepButton("−", () => Step(-1)));
        Grid.SetColumn(input, 1); row.Children.Add(input);
        if (unit.Length != 0)
        {
            var suffix = new TextBlock
            {
                Text = unit, FontFamily = EditorFontStyles.Ui,
                FontSize = EditorFontStyles.Caption, Foreground = EditorTheme.TextSub,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0)
            };
            Grid.SetColumn(suffix, 2); row.Children.Add(suffix);
        }
        var plus = CreateStepButton("+", () => Step(1));
        Grid.SetColumn(plus, 3); row.Children.Add(plus);
        EditorNumericGesture.Attach(input, adjust, commit);
        return row;

        void Step(double direction) { adjust(direction); commit?.Invoke(); }
    }

    internal static Button CreateStepButton(string caption, Action click)
    {
        var button = new Button { Content = caption };
        EditorControlStyles.ApplyButton(button);
        button.MinWidth = 0;
        button.Width = 18;
        button.Padding = new Thickness(0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.Focusable = false;
        button.Click += (_, _) => click();
        return button;
    }
}
