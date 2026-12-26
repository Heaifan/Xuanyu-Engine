using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private Border BuildGraphCard(XylMathGraphNode node)
    {
        var header = BuildGraphHeader(node);
        var value = BuildGraphValue(node);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3,
            HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 0, 3) };
        if (node.Kind != XylMathNodeKind.Output)
        {
            actions.Children.Add(GraphIcon("编辑", "M3 12 L3 15 H6 L14 7 11 4 Z M9 6 L12 9", () => EditGraphNode(node)));
            actions.Children.Add(GraphIcon("单位", "M2 4 H14 V12 H2 Z M5 4 V8 M8 4 V7 M11 4 V8", () => EditUnit(GraphRow(node))));
            actions.Children.Add(GraphIcon("删除", "M3 4 H13 M5 4 V14 H11 V4 M6 2 H10", () => DeleteGraphNode(node)));
        }
        else actions.Children.Add(GraphIcon("取消输出", "M3 3 L13 13 M13 3 L3 13", () => DeleteGraphNode(node)));
        var body = new Grid { RowDefinitions = new($"{GraphHeaderHeight},{GraphPortCount(node) * GraphPortHeight},{GraphValueHeight(node)},{GraphActionHeight}") };
        Place(body, header, 0, 0); Place(body, value, 2, 0);
        Place(body, new Border { Child = actions, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 1, 0, 0),
            Margin = new Thickness(8, 0, 8, 0) }, 3, 0);
        var layout = new Grid { Children = { body } };
        AddWireSockets(layout, node);
        var card = new Border { Child = layout, Background = EditorTheme.PanelBg, BorderBrush = XylMathNodePalette.Border(node.Kind),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), ClipToBounds = true };
        WireGraphCardCommands(card, node);
        WireGraphDrag(header, card, node); return card;
    }
    private Button GraphIcon(string tip, string geometry, Action action)
    {
        var button = EditorPropertyChoices.Button("", tip, () => Run(action));
        button.Width = 24; button.Height = 24; button.MinWidth = 0; button.MinHeight = 0; button.Padding = new Thickness(3, 0);
        button.Content = new Avalonia.Controls.Shapes.Path { Data = EditorSvgGeometry.Parse(geometry),
            Width = 14, Height = 14, Stroke = EditorTheme.TextMain, StrokeThickness = 1.3,
            Stretch = Stretch.Uniform, Fill = Brushes.Transparent, IsHitTestVisible = false };
        Avalonia.Automation.AutomationProperties.SetName(button, tip); return button;
    }
    private XylEditRow GraphRow(XylMathGraphNode node) => (node.Kind == XylMathNodeKind.Input ? _inputs : _formulas)
        .Single(r => r.Identifier == node.Name);
    private void EditGraphNode(XylMathGraphNode node)
    {
        RequireSource();
        if (node.Kind != XylMathNodeKind.Input) { EditFormula(GraphRow(node)); return; }
        var parameter = _session.Definition.Inputs.Single(p => p.Name == node.Name);
        var value = new TextBox { Text = XylEditRow.FormatValue(parameter.DefaultValue), MinWidth = 240 };
        var boolean = EditorPropertyChoices.Choice(["false", "true"], parameter.DefaultValue.IsBoolean && parameter.DefaultValue.AsBoolean() ? 1 : 0);
        _dialog("输入参数 · " + node.Name, parameter.DefaultValue.IsBoolean ? boolean : value, () =>
            CommitGraphInputValue(node, parameter.DefaultValue.IsBoolean ? (boolean.SelectedIndex == 1 ? "true" : "false") : value.Text ?? ""));
    }
    private void CommitGraphInputValue(XylMathGraphNode node, string text)
    {
        RequireSource(); var model = _session.Definition;
        var parameter = model.Inputs.Single(p => p.Name == node.Name);
        var replacement = (GraphRow(node).Snapshot() with { Value = text }).ToParameter();
        if (replacement.DefaultValue.IsBoolean != parameter.DefaultValue.IsBoolean) throw new FormatException("请在表格中切换参数类型。");
        _session.ApplyDefinition(model with { Inputs = model.Inputs.Select(p => p.Name == node.Name ? replacement : p).ToArray() });
        Refresh(true);
    }
}