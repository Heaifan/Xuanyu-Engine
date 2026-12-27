using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private string GraphMetadata(XylMathGraphNode node)
    {
        var model = _session.Definition;
        var input = model.Inputs.FirstOrDefault(p => p.Name == node.Name);
        bool boolean = input is not null ? input.DefaultValue.IsBoolean : model.Formulas.Single(f => f.Name == node.Name).IsBoolean;
        return (boolean ? "Bool" : "Float64") + (node.Unit.Length == 0 ? "" : " · " + node.Unit);
    }
    private Control BuildGraphValue(XylMathGraphNode node)
    {
        if (IsGraphProcessor(node)) return BuildProcessorValue(node);
        var grid = new Grid { RowDefinitions = new($"{GraphMetaHeight},{GraphInputHeight},{EditorSpacing.Sm}"), Margin = new Thickness(EditorSpacing.Md, 0) };
        var metadata = GraphText(GraphMetadata(node), EditorTheme.TextSub); metadata.FontSize = 11;
        if (node.Kind == XylMathNodeKind.Input)
        {
            metadata.DoubleTapped += (_, e) => { e.Handled = true; Run(() => EditUnit(GraphRow(node))); };
            Place(grid, BuildGraphInputValue(node), 1, 0);
        }
        else Place(grid, GraphResultText(node, 18), 1, 0);
        Place(grid, metadata, 0, 0); return grid;
    }
    private Control BuildGraphInputValue(XylMathGraphNode node)
    {
        var parameter = _session.Definition.Inputs.Single(p => p.Name == node.Name);
        if (parameter.DefaultValue.IsBoolean)
        {
            var choice = GraphButton(node.Text, () => EditGraphNode(node));
            choice.Height = GraphInputHeight; choice.HorizontalAlignment = HorizontalAlignment.Stretch;
            return choice;
        }
        var box = new TextBox { Text = node.Text, Height = GraphInputHeight, MinHeight = 0, MinWidth = 0,
            FontSize = 15, Padding = new Thickness(EditorSpacing.Sm, 1), Margin = new Thickness(0, 0, 5, 0),
            VerticalContentAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(box, "编辑默认值 · Enter 提交 / Esc 或离开取消");
        box.LostFocus += (_, _) => box.Text = node.Text;
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { box.Text = node.Text; _graphCanvas.Focus(); e.Handled = true; return; }
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            Run(() => CommitGraphInputValue(node, box.Text ?? ""));
        };
        return box;
    }
    private Control BuildProcessorValue(XylMathGraphNode node)
    {
        var body = new Grid { RowDefinitions = new($"{GraphExpressionHeight},{EditorSpacing.Xs},{GraphResultHeight},{EditorSpacing.Xs}"), Margin = new Thickness(EditorSpacing.Md, 0) };
        var formula = new Grid { ColumnDefinitions = new("28,*"), ColumnSpacing = EditorSpacing.Xs };
        var fx = GraphIcon("公式编辑器", EditorIconPaths.Formula, () => EditGraphNode(node)); fx.MinWidth = 0; fx.Padding = new Thickness(0);
        fx.Width = 28; fx.MinWidth = 28; fx.HorizontalAlignment = HorizontalAlignment.Stretch;
        fx.HorizontalContentAlignment = HorizontalAlignment.Center; fx.Height = 28; fx.MinHeight = 0; fx.Foreground = XylMathNodePalette.For(node.Kind).Accent;
        var expression = GraphButton(node.Text, () => EditGraphNode(node));
        expression.MinWidth = 0; expression.MinHeight = 0; expression.Height = GraphExpressionHeight;
        expression.Padding = new Thickness(5, 1); expression.HorizontalAlignment = HorizontalAlignment.Stretch;
        expression.HorizontalContentAlignment = HorizontalAlignment.Left;
        expression.Content = new TextBlock { Text = node.Text, FontSize = 12, TextWrapping = TextWrapping.Wrap,
            MaxHeight = 32, ClipToBounds = true, VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(expression, node.Name + " = " + node.Text);
        Place(formula, fx, 0, 0); Place(formula, expression, 0, 1); Place(body, formula, 0, 0);
        var result = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = EditorSpacing.Xs, Margin = new Thickness(0, 0, 5, 0) };
        var caption = GraphText("计算结果", EditorTheme.TextSub);
        caption.FontSize = 11; caption.DoubleTapped += (_, e) => { e.Handled = true; Run(() => EditUnit(GraphRow(node))); };
        var value = GraphResultText(node, 18); value.MaxWidth = 185;
        Place(result, caption, 0, 0); Place(result, value, 0, 1);
        Place(body, new Border { Child = result, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 1, 0, 0) }, 2, 0);
        return body;
    }
    private TextBlock GraphResultText(XylMathGraphNode node, double size)
    {
        bool available = _graphValues.TryGetValue(node.Name, out var value);
        var text = GraphText(available ? value! + (node.Unit.Length == 0 ? "" : " " + node.Unit) : "—", available ? XylMathNodePalette.Result : EditorTheme.TextSub);
        text.FontSize = size; text.FontWeight = FontWeight.SemiBold; text.TextAlignment = TextAlignment.Right;
        return text;
    }
}