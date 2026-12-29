using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal static class EditorMathPreview
{
    public static Control Build(XylMathPreview node, double size = 16) => node.Kind switch
    {
        XylMathKind.Text => new TextBlock
        {
            Text = node.Text,
            FontFamily = EditorFontStyles.Math,
            FontSize = size,
            FontStyle = IsVariableToken(node.Text) ? FontStyle.Italic : FontStyle.Normal,
            VerticalAlignment = VerticalAlignment.Center
        },
        XylMathKind.Sequence => Sequence(node, size),
        XylMathKind.Fraction => Fraction(node, size),
        XylMathKind.Power => Power(node, size),
        XylMathKind.Radical => Radical(node, size),
        _ => throw new InvalidOperationException("未知公式布局。")
    };
    private static bool IsVariableToken(string text) =>
        text.Length > 0 &&
        (char.IsLetter(text[0]) || text[0] == '_') &&
        text.All(character => char.IsLetterOrDigit(character) || character == '_') &&
        text is not "true" and not "false";
    private static Control Sequence(XylMathPreview node, double size)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var child in node.Children) row.Children.Add(Build(child, size));
        return row;
    }
    private static Control Fraction(XylMathPreview node, double size)
    {
        var column = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
        var top = Build(node.Children[0], size); top.HorizontalAlignment = HorizontalAlignment.Center;
        var bottom = Build(node.Children[1], size); bottom.HorizontalAlignment = HorizontalAlignment.Center;
        column.Children.Add(top); column.Children.Add(new Border { Height = 1, Background = EditorTheme.TextMain });
        column.Children.Add(bottom); return column;
    }
    private static Control Power(XylMathPreview node, double size)
    {
        var grid = new Grid { ColumnDefinitions = new("Auto,Auto"), VerticalAlignment = VerticalAlignment.Center };
        var basis = Build(node.Children[0], size); basis.VerticalAlignment = VerticalAlignment.Center;
        var exponent = Build(node.Children[1], Math.Max(9, size * .72));
        exponent.VerticalAlignment = VerticalAlignment.Top; exponent.Margin = new Thickness(0, 0, 0, size * .85);
        EditorPropertyChoices.Place(grid, basis, 0);
        EditorPropertyChoices.Place(grid, exponent, 1);
        return grid;
    }
    private static Control Radical(XylMathPreview node, double size)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(new TextBlock { Text = "√", FontFamily = EditorFontStyles.Math, FontSize = size * 1.3, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(new Border { BorderBrush = EditorTheme.TextMain, BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(2, 0), Child = Build(node.Children[0], size) }); return row;
    }
}