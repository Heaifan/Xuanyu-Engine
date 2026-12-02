using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Right;

public sealed partial class RightPropertyGroup
{
    public void AddControl(Control control) => _rows.Children.Add(control);

    public void AddSubheading(string title)
    {
        _rows.Children.Add(new TextBlock
        {
            Text = title, Classes = { EditorDisplayStyles.HintClass },
            FontWeight = FontWeight.SemiBold,
            Margin = new Thickness(8, 3, 0, 1)
        });
    }

    public void AddText(string name, string value)
    {
        var grid = CreateRow(name);
        var text = new TextBlock
        {
            Text = value, Classes = { EditorDisplayStyles.LabelClass },
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        ToolTip.SetTip(text, value);
        Grid.SetColumn(text, 1);
        grid.Children.Add(text);
        _rows.Children.Add(grid);
    }

    public void AddVisibility(bool visible, Action<bool> onChanged)
    {
        var grid = CreateRow("视口可见");
        grid.Height = 28;
        var check = new CheckBox
        {
            IsChecked = visible,
            MinHeight = 24,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 4, 0)
        };
        check.Click += (_, _) => onChanged(check.IsChecked == true);
        Grid.SetColumn(check, 1);
        grid.Children.Add(check);
        _rows.Children.Add(grid);
    }

    public void AddNumber(string name, float value,
        Action<float> onChanged, float step = 0.1f) =>
        _rows.Children.Add(new RightNumberField(name, value, step, onChanged));

    private static Grid CreateRow(string name)
    {
        var grid = new Grid
        {
            Height = 24,
            Margin = new Thickness(8, 0), ColumnSpacing = 4,
            ColumnDefinitions = new ColumnDefinitions("74,*")
        };
        grid.Children.Add(new TextBlock
        {
            Text = name, Classes = { EditorDisplayStyles.HintClass },
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        ToolTip.SetTip(grid.Children[0], name);
        return grid;
    }
}