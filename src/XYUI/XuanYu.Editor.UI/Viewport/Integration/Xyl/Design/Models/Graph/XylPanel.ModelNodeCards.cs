using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private Border BuildInputNode(XylModelSourceSelection key, XylModelParameter parameter)
    {
        var body = new StackPanel { Spacing = EditorSpacing.Xs, Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Xs) };
        body.Children.Add(PortRow(parameter.DefaultValue.IsBoolean ? "boolean" : "float64", parameter.Unit, false, true));
        var value = EditorPropertyChoices.Button(XylEditRow.FormatValue(parameter.DefaultValue), "编辑默认值", () => EditNodeParameter(key));
        value.HorizontalAlignment = HorizontalAlignment.Stretch; body.Children.Add(value);
        return NodeCard(key, "输入", body, true);
    }
    private Border BuildOutputNode(XylModelSourceSelection key, XylModelOutput output, string[] dependencies)
    {
        var body = new StackPanel { Spacing = EditorSpacing.None, Margin = new Thickness(EditorSpacing.Md, EditorSpacing.Xs) };
        var parameters = _document.Model.Definition.Parameters.ToDictionary(p => p.Name, StringComparer.Ordinal);
        foreach (var name in dependencies)
        {
            bool found = parameters.TryGetValue(name, out var p);
            var port = PortRow(name, found ? XylEditRow.FormatValue(p!.DefaultValue) : "未定义", true, false);
            if (!found) port.Background = EditorTheme.AccentSoft;
            body.Children.Add(port);
        }
        var formula = new Grid { ColumnDefinitions = new("28,*"), ColumnSpacing = EditorSpacing.Xs, Margin = new Thickness(0, EditorSpacing.Sm, 0, EditorSpacing.Xs) };
        Place(formula, EditorPropertyChoices.Button("ƒx", "编辑公式", () => EditNodeFormula(key)), 0, 0);
        var expr = EditorPropertyChoices.Button(output.Expression, "编辑表达式", () => EditNodeFormula(key));
        expr.Content = new TextBlock { Text = output.Expression, TextTrimming = TextTrimming.CharacterEllipsis };
        expr.HorizontalAlignment = HorizontalAlignment.Stretch; Place(formula, expr, 0, 1); body.Children.Add(formula);
        body.Children.Add(new TextBlock { Text = (output.IsBoolean ? "boolean" : "float64") + "  " + output.Unit,
            FontSize = 11, Foreground = EditorTheme.TextSub });
        body.Children.Add(PortRow("结果", NodeResult(output), false, true));
        return NodeCard(key, "输出", body, false);
    }
    private Border NodeCard(XylModelSourceSelection key, string category, Control body, bool input)
    {
        var header = new Grid { ColumnDefinitions = new("*,Auto"), Height = 28, Background = input ? EditorTheme.PanelHeaderBg : EditorTheme.AccentSoft };
        var title = Label(key.Name); title.Margin = new Thickness(EditorSpacing.Md, 0); title.VerticalAlignment = VerticalAlignment.Center;
        Place(header, title, 0, 0);
        Place(header, new TextBlock { Text = category, Margin = new Thickness(EditorSpacing.Md, 0), VerticalAlignment = VerticalAlignment.Center,
            Foreground = EditorTheme.TextSub }, 0, 1);
        var node = new Border { Background = EditorTheme.PanelBg, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, ClipToBounds = true,
            Child = new StackPanel { Children = { header, body } } };
        WireNodeDrag(header, node, key);
        node.PointerPressed += (_, e) => { if (e.GetCurrentPoint(node).Properties.IsLeftButtonPressed) SelectModelItem(key); };
        _previewNodes.Add((key, node)); return node;
    }
    private static Border PortRow(string name, string value, bool left, bool right)
    {
        var row = new Grid { ColumnDefinitions = new("12,*,Auto,12"), Height = 24, Margin = new Thickness(-8, 0) };
        if (left) Place(row, PortSocket(true), 0, 0);
        var nameLabel = new TextBlock { Text = name, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        var valueLabel = new TextBlock { Text = value, FontSize = 11, MaxWidth = 132, TextTrimming = TextTrimming.CharacterEllipsis,
            Foreground = EditorTheme.TextSub, VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(nameLabel, name); ToolTip.SetTip(valueLabel, value);
        Place(row, nameLabel, 0, 1); Place(row, valueLabel, 0, 2);
        if (right) Place(row, PortSocket(false), 0, 3);
        return new Border { Child = row };
    }
    private static Control PortSocket(bool left)
    {
        var socket = new Grid { Width = 12, Height = 12 };
        socket.Children.Add(new Border { Background = EditorTheme.Accent, Width = 7, Height = 1,
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Right });
        socket.Children.Add(new Avalonia.Controls.Shapes.Ellipse { Width = 8, Height = 8, Fill = EditorTheme.Accent });
        return socket;
    }
    private string NodeResult(XylModelOutput output)
    {
        string value;
        try
        {
            var parameters = _document.Model.Definition.Parameters.ToDictionary(p => p.Name, p => p.DefaultValue, StringComparer.Ordinal);
            var result = XylExpression.Parse(output.Expression).Evaluate(parameters);
            value = result.IsBoolean == output.IsBoolean ? XylEditRow.FormatValue(result) : "类型不匹配";
        }
        catch (XylException error) { value = "计算失败：" + error.Message; }
        return value;
    }
}