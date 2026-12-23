using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class EditorNumericInput
{
    internal static Control Wrap(TextBox input, decimal step, string unit = "", Action? commit = null)
    {
        input.Height = input.MinHeight = 24;
        input.MinWidth = 0;
        input.Padding = new Thickness(3, 0);
        input.TextAlignment = TextAlignment.Right;
        var row = new Grid { ColumnDefinitions = new("18,*,Auto,18"), Height = 24 };
        row.Children.Add(Button("−", () => Adjust(input, -step, commit)));
        Grid.SetColumn(input, 1); row.Children.Add(input);
        if (unit.Length != 0)
        {
            var suffix = new TextBlock { Text = unit, Foreground = EditorTheme.TextSub,
                FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0) };
            Grid.SetColumn(suffix, 2); row.Children.Add(suffix);
        }
        var plus = Button("+", () => Adjust(input, step, commit));
        Grid.SetColumn(plus, 3); row.Children.Add(plus);
        return row;
    }

    private static Button Button(string text, Action click)
    {
        var button = new Button { Content = text, Width = 18, MinWidth = 0,
            Height = 24, MinHeight = 24, Padding = new Thickness(0), Focusable = false,
            HorizontalContentAlignment = HorizontalAlignment.Center };
        button.Click += (_, _) => click();
        return button;
    }

    private static void Adjust(TextBox input, decimal step, Action? commit)
    {
        if (!decimal.TryParse(input.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            return;
        input.Text = (value + step).ToString(CultureInfo.InvariantCulture);
        commit?.Invoke();
    }
}
