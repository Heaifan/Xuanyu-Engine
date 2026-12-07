using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private const double GraphHeaderHeight = 24, GraphActionHeight = 25, GraphPortHeight = 18;
    private static double GraphValueHeight(XylMathGraphNode node) =>
        node.Kind is XylMathNodeKind.Formula or XylMathNodeKind.Reference ? 38 : 29;
    private static Size GraphCardSize(XylMathGraphNode node, int ports)
    {
        double width = node.Kind switch { XylMathNodeKind.Reference => 195, XylMathNodeKind.Formula => 180, _ => 140 };
        return new Size(width, GraphHeaderHeight + GraphValueHeight(node) + GraphPortHeight * (node.Kind == XylMathNodeKind.Output ? 0 : ports) + GraphActionHeight + 2);
    }
    private static double InputSocketY(XylMathGraphNode node, int index) =>
        node.Kind == XylMathNodeKind.Output ? OutputSocketY(node) :
        GraphHeaderHeight + GraphValueHeight(node) + GraphPortHeight * (index + 0.5);
    private static double OutputSocketY(XylMathGraphNode node) => GraphHeaderHeight + GraphValueHeight(node) / 2;
    private Control BuildGraphHeader(XylMathGraphNode node)
    {
        string title = node.Kind switch
        {
            XylMathNodeKind.Input => "输入参数", XylMathNodeKind.Formula => "自由公式",
            XylMathNodeKind.Reference => "引用 · " + string.Join(", ", node.Aliases.Select(ReferenceDisplayName)), _ => "公开输出"
        };
        var label = GraphText(title, EditorTheme.TextSub); label.FontSize = 11;
        var name = GraphText(node.Name, EditorTheme.TextMain); name.FontWeight = FontWeight.SemiBold;
        name.TextAlignment = TextAlignment.Right;
        var grid = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 5, Margin = new Thickness(7, 0) };
        var nameHost = new ContentControl { Content = name, MaxWidth = 82, VerticalContentAlignment = VerticalAlignment.Center };
        Place(grid, label, 0, 0); Place(grid, nameHost, 0, 1);
        WireGraphName(nameHost, name, node);
        return new Border { Background = XylMathNodePalette.For(node.Kind).Header, Child = grid };
    }
    private Control BuildGraphValue(XylMathGraphNode node)
    {
        string result = _graphValues.TryGetValue(node.Name, out var value) ? value : "—";
        if (node.Kind == XylMathNodeKind.Output)
        {
            string text = node.Name + " = " + result + (node.Unit.Length == 0 ? "" : " " + node.Unit);
            return new Border { Child = GraphText(text, EditorTheme.Accent), Margin = new Thickness(14, 0, 12, 0) };
        }
        Action editUnit = () => Run(() => EditUnit(GraphRow(node)));
        Control body = node.Kind == XylMathNodeKind.Input
            ? XylGraphEquation.ValueWithUnit(node.Text, node.Unit, EditorTheme.TextMain, editUnit)
            : new XylGraphEquation(node.Name, node.Text, result, node.Unit, editUnit);
        body.DoubleTapped += (_, e) => { e.Handled = true; Run(() => EditGraphNode(node)); };
        return new Border { Child = body, Margin = new Thickness(12, 0, 12, 0) };
    }
    private static TextBlock GraphText(string text, IBrush brush)
    {
        var label = new TextBlock { Text = text, Foreground = brush, TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(label, text); return label;
    }
}