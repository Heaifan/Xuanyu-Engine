using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightNumberField
{
    private Grid CreateStepper()
    {
        var grid = new Grid { ColumnDefinitions = new("18,*,18") };
        var minus = StepButton("−", -1);
        var plus = StepButton("+", 1);
        Grid.SetColumn(_surface, 1);
        Grid.SetColumn(plus, 2);
        grid.Children.Add(minus);
        grid.Children.Add(_surface);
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
