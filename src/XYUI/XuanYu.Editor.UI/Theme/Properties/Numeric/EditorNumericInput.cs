using Avalonia.Input;
using Avalonia.Interactivity;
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
        input.Padding = new Thickness(3, 0);
        input.TextAlignment = TextAlignment.Right;
        var row = new Grid { ColumnDefinitions = new("18,*,Auto,18"), Height = EditorControlStyles.Height };
        row.Children.Add(Button("−", () => Step(-1)));
        Grid.SetColumn(input, 1); row.Children.Add(input);
        if (unit.Length != 0)
        {
            var suffix = new TextBlock { Text = unit, Foreground = EditorTheme.TextSub,
                FontSize = 11, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0) };
            Grid.SetColumn(suffix, 2); row.Children.Add(suffix);
        }
        var plus = Button("+", () => Step(1));
        Grid.SetColumn(plus, 3); row.Children.Add(plus);
        EditorNumericGesture.Attach(input, adjust, commit);
        return row;

        void Step(double direction) { adjust(direction); commit?.Invoke(); }
    }

    private static Button Button(string text, Action click)
    {
        var button = new Button { Content = text, Width = 18, MinWidth = 0,
            Height = EditorControlStyles.Height, MinHeight = EditorControlStyles.Height, Padding = new Thickness(0), Focusable = false,
            HorizontalContentAlignment = HorizontalAlignment.Center };
        button.Click += (_, _) => click();
        return button;
    }

}
