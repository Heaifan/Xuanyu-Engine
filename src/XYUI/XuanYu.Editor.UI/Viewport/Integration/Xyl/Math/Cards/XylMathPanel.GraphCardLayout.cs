using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private const double GraphHeaderHeight = 28, GraphActionHeight = 28, GraphPortHeight = 24;
    private const double GraphMetaHeight = 20, GraphInputHeight = 28, GraphExpressionHeight = 36, GraphResultHeight = 36;
    private static bool IsGraphProcessor(XylMathGraphNode node) => node.Kind is XylMathNodeKind.Formula or XylMathNodeKind.Reference;
    private static double GraphValueHeight(XylMathGraphNode node) => IsGraphProcessor(node)
        ? GraphExpressionHeight + GraphResultHeight + EditorSpacing.Md : GraphMetaHeight + GraphInputHeight + EditorSpacing.Sm;
    private int GraphPortCount(XylMathGraphNode node) => IsGraphProcessor(node) ? _wirePorts[node].Count : 0;
    private Size GraphCardSize(XylMathGraphNode node, int ports)
    {
        double width = TextWidth(node.Name, 13) + TextWidth(GraphCategory(node), 11) + 30;
        double minimum = IsGraphProcessor(node) ? 260 : node.Kind == XylMathNodeKind.Input ? 188 : 174;
        if (IsGraphProcessor(node))
        {
            width = Math.Max(width, TextWidth(node.Text, 12) + 60);
            foreach (var port in _wirePorts[node]) width = Math.Max(width, TextWidth(port.Label, 12) + 102);
        }
        else width = Math.Max(width, TextWidth(GraphMetadata(node), 11) + 28);
        width = Math.Clamp(Math.Ceiling(width), minimum, 420);
        return new Size(width, GraphHeaderHeight + GraphValueHeight(node) + GraphPortHeight *
            (IsGraphProcessor(node) ? ports : 0) + GraphActionHeight + 2);
    }
    private static double TextWidth(string text, double fontSize)
    {
        var label = new TextBlock { Text = text, FontSize = fontSize };
        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); return label.DesiredSize.Width;
    }
    private double InputSocketY(XylMathGraphNode node, int index) => node.Kind == XylMathNodeKind.Output
        ? OutputSocketY(node) : GraphHeaderHeight + GraphPortHeight * (index + 0.5);
    private double OutputSocketY(XylMathGraphNode node) => IsGraphProcessor(node)
        ? GraphHeaderHeight + GraphPortHeight * GraphPortCount(node) + GraphExpressionHeight + EditorSpacing.Xs + GraphResultHeight / 2
        : GraphHeaderHeight + GraphMetaHeight + GraphInputHeight / 2;
    private static string GraphCategory(XylMathGraphNode node) => node.Kind switch
    {
        XylMathNodeKind.Input => "输入参数", XylMathNodeKind.Formula => "自由公式",
        XylMathNodeKind.Reference => "模型引用", _ => "公开输出"
    };
    private Control BuildGraphHeader(XylMathGraphNode node)
    {
        var palette = XylMathNodePalette.For(node.Kind);
        var name = GraphText(node.Name, palette.Accent); name.FontSize = 13; name.FontWeight = FontWeight.SemiBold;
        var category = GraphText(GraphCategory(node), EditorTheme.TextSub); category.FontSize = 11;
        if (node.Kind == XylMathNodeKind.Reference)
            ToolTip.SetTip(category, "模型引用 · " + string.Join(", ", node.Aliases.Select(ReferenceDisplayName)));
        var grid = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = EditorSpacing.Md, Margin = new Thickness(EditorSpacing.Md, 0) };
        var nameHost = new ContentControl { Content = name, VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        Place(grid, nameHost, 0, 0); Place(grid, category, 0, 1); WireGraphName(nameHost, name, node);
        return new Border { Background = palette.Header, BorderBrush = palette.Accent,
            BorderThickness = new Thickness(3, 0, 0, 0), Child = grid };
    }
    private static TextBlock GraphText(string text, IBrush brush)
    {
        var label = new TextBlock { Text = text, Foreground = brush, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(label, text); return label;
    }
}