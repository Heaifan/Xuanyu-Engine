using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private StackPanel ObjectNodeRows(XylExperimentObject item)
    {
        var rows = new StackPanel();
        foreach (var (property, index) in item.Properties.Select((p, i) => (p, i)))
        {
            string label = PortName(property.Name, property.Unit), value = XylEditRow.FormatValue(property.Value);
            string type = property.Value.IsBoolean ? "boolean" : "float64";
            rows.Children.Add(NodeLine(label, value, false, XylExperimentPalette.Object.Accent,
                $"{label} = {value} · {type} · 双击修改数值", () => EditNodeProperty(item.Id, property), socket =>
                    WireNodeSocket(socket, new(item.Id, property.Id, index, property.Value.IsBoolean))));
        }
        if (rows.Children.Count == 0) rows.Children.Add(NodeLine("无属性", "", null, XylExperimentPalette.Object.Accent, "无属性"));
        return rows;
    }

    private StackPanel ModelNodeRows(XylExperimentModelEntry item)
    {
        var rows = new StackPanel();
        Guid?[] ids = _session.State.Objects.Length == 0 ? [null] : _session.State.Objects.Select(o => (Guid?)o.Object.Id).ToArray();
        var sources = ids.Select(id => _session.EffectiveInputsFor(new(id, item.InstanceId))).ToArray();
        foreach (var (parameter, index) in item.Model.Parameters.Select((p, i) => (p, i)))
        {
            var descriptions = sources.Select(s => DescribeInput(s.GetValueOrDefault(parameter.Name, new XylExperimentInput.Default()), parameter))
                .Distinct().ToArray();
            string overview = descriptions.Length == 1 ? descriptions[0] : $"{descriptions.Length} 种来源";
            rows.Children.Add(NodeLine(PortName(parameter.Name, parameter.Unit), overview, true, XylExperimentPalette.Model.Accent,
                InputOverview(parameter, sources) + " · 双击设置输入", () => EditNodeInput(item, parameter), socket =>
                    _nodeTargets.Add(new(item.InstanceId, parameter.Name, index, parameter.DefaultValue.IsBoolean), socket)));
        }
        foreach (var port in item.Model.OutputPorts)
            rows.Children.Add(NodeLine(PortName(port.Name, port.Unit), "输出", false, XylExperimentPalette.Model.Accent, "输出 · " + PortName(port.Name, port.Unit)));
        if (rows.Children.Count == 0) rows.Children.Add(NodeLine("无端口", "", null, XylExperimentPalette.Model.Accent, "无端口"));
        rows.Children.Add(FormulaPreview(item, inNode: true));
        return rows;
    }

    private Control NodeLine(string name, string value, bool? input, IBrush accent, string hint, Action? edit = null, Action<Border>? wire = null)
    {
        var row = new Grid { ColumnDefinitions = new("8,*,*,8"), Height = NodeRowHeight,
            Background = Brushes.Transparent };
        var label = NodeText(name); label.Margin = new Thickness(EditorSpacing.Xs, 0, EditorSpacing.Micro, 0);
        var detail = NodeText(value); detail.Foreground = EditorTheme.TextSub;
        detail.TextAlignment = TextAlignment.Right; detail.Margin = new Thickness(EditorSpacing.Micro, 0, EditorSpacing.Xs, 0);
        Place(row, label, 0, 1); Place(row, detail, 0, 2);
        if (input is bool left)
        {
            var socket = new Border { Background = Brushes.Transparent, Child = new Border { Width = 6, Height = 6,
                CornerRadius = new CornerRadius(3), Background = accent, IsHitTestVisible = false,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            Place(row, socket, 0, left ? 0 : 3); wire?.Invoke(socket);
        }
        ToolTip.SetTip(row, hint);
        if (edit is not null) WireNodeEdit(row, edit);
        return row;
    }

    private static TextBlock NodeText(string text) => new()
    {
        Text = text, FontSize = 12, Foreground = EditorTheme.TextMain, VerticalAlignment = VerticalAlignment.Center,
        TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis
    };
    private static string PortName(string name, string unit) => unit.Length == 0 ? name : $"{name} / {unit}";
}