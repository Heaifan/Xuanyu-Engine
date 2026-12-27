using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private readonly HashSet<Guid> _inputExpanded = [];
    private readonly Dictionary<Guid, Guid?> _inputObjects = [];

    private Control ModelInputs(XylExperimentModelEntry item)
    {
        var body = new StackPanel { Spacing = EditorSpacing.Micro };
        var objects = _session.State.Objects;
        Guid?[] ids = objects.Length == 0 ? [null] : objects.Select(o => (Guid?)o.Object.Id).ToArray();
        var pairs = ids.Select(id => new XylExperimentPair(id, item.InstanceId)).ToArray();
        var inputs = pairs.Select(pair => _session.EffectiveInputsFor(pair)).ToArray();
        var ports = new Grid { ColumnDefinitions = new("3*,2*"), ColumnSpacing = EditorSpacing.Xs };
        Place(ports, PortColumn("输入 · 实际来源", item.Model.Parameters.Select(p =>
            InputOverview(p, inputs)), XylExperimentPalette.Object.Accent, XylExperimentPalette.Object.Header), 0, 0);
        Place(ports, PortColumn($"输出 · {item.Model.OutputPorts.Count}", item.Model.OutputPorts.Select(p =>
            $"{p.Name} {p.Unit}"), XylExperimentPalette.Experiment.Accent, XylExperimentPalette.Experiment.Header), 0, 1);
        body.Children.Add(ports);
        body.Children.Add(FormulaPreview(item));
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        var edit = ButtonFor("编辑实验模型…", () => Run(() => EditModelCopy(item)));
        body.Children.Add(actions);
        if (item.Model.Parameters.Count > 0)
            actions.Children.Add(ButtonFor("输入设置…", () => Run(() => OpenModelInputSettings(item))));
        actions.Children.Add(edit);
        return body;
    }

    private string InputOverview(XylModelParameter parameter, IReadOnlyDictionary<string, XylExperimentInput>[] sources)
    {
        var labels = sources.Select(s => DescribeInput(s.GetValueOrDefault(parameter.Name, new XylExperimentInput.Default()), parameter)).ToArray();
        string summary = string.Join("；", labels.GroupBy(s => s).Select(g => g.Count() == 1 ? g.Key : $"{g.Key}（{g.Count()} 个组合）"));
        return parameter.Name + " · " + summary;
    }
    private string DescribeInput(XylExperimentInput input, XylModelParameter parameter)
    {
        if (input is XylExperimentInput.Bound b)
        {
            var item = _session.State.Objects.First(o => o.Object.Id == b.ObjectId).Object;
            var property = item.Properties.First(p => p.Id == b.PropertyId);
            return $"{item.Name}/{property.Name} = {XylEditRow.FormatValue(property.Value)}";
        }
        return Modes[ModeOf(input)] + " " + InputText(input, parameter);
    }
}