using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed class XylGraphEquation : Grid
{
    public XylGraphEquation(string name, string expression, string result, string unit, Action editUnit)
    {
        ColumnDefinitions = new("Auto,Auto,*"); ColumnDefinitions[0].MaxWidth = 64;
        RowDefinitions = new("*,*"); ColumnSpacing = EditorSpacing.Xs;
        Add(name, 0, 0, EditorTheme.TextMain, TextAlignment.Right);
        Add("=", 0, 1, EditorTheme.TextMain);
        Add(expression, 0, 2, EditorTheme.TextMain);
        Add("=", 1, 1, EditorTheme.Accent);
        var value = ValueWithUnit(result, unit, EditorTheme.Accent, editUnit);
        SetRow(value, 1); SetColumn(value, 2); Children.Add(value);
    }
    internal static Control ValueWithUnit(string value, string unit, IBrush brush, Action editUnit)
    {
        var label = Label(value, brush);
        if (unit.Length == 0) return label;
        var grid = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = EditorSpacing.Xs };
        grid.ColumnDefinitions[0].MaxWidth = 76;
        grid.Children.Add(label);
        var unitLabel = Label(unit, EditorTheme.TextSub);
        unitLabel.DoubleTapped += (_, e) => { e.Handled = true; editUnit(); };
        SetColumn(unitLabel, 1); grid.Children.Add(unitLabel); return grid;
    }
    private void Add(string text, int row, int column, IBrush brush, TextAlignment alignment = TextAlignment.Left)
    {
        var label = Label(text, brush); label.TextAlignment = alignment;
        SetRow(label, row); SetColumn(label, column); Children.Add(label);
    }
    private static TextBlock Label(string text, IBrush brush)
    {
        var label = new TextBlock { Text = text, Foreground = brush, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(label, text); return label;
    }
}