using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightNumberField
{
    private Grid CreateStepper(string unit)
    {
        var grid = new Grid { ColumnDefinitions = new("18,*,Auto,18") };
        var minus = StepButton("−", -1);
        var plus = StepButton("+", 1);
        Grid.SetColumn(_surface, 1);
        Grid.SetColumn(plus, 3);
        grid.Children.Add(minus);
        grid.Children.Add(_surface);
        if (unit.Length != 0)
        {
            var suffix = new TextBlock { Text = unit, FontSize = EditorFontStyles.Caption,
                FontFamily = EditorFontStyles.Ui, Foreground = EditorTheme.TextSub,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0) };
            Grid.SetColumn(suffix, 2);
            grid.Children.Add(suffix);
        }
        grid.Children.Add(plus);
        return grid;
    }

    private Button StepButton(string caption, float direction)
    {
        var button = new Button { Content = caption };
        EditorControlStyles.ApplyButton(button);
        button.MinWidth = 0;
        button.Width = 18;
        button.Padding = new Thickness(0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.Focusable = false;
        button.Click += (_, _) =>
        {
            FinishEdit();
            Apply(TransformNumber.Step(_value, _step, direction));
        };
        return button;
    }
}
