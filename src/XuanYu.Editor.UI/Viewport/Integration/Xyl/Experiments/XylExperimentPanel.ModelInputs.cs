using Avalonia;
using Avalonia.Controls;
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
        var body = new StackPanel { Spacing = 5 };
        var objects = _session.State.Objects;
        Guid?[] ids = objects.Length == 0 ? [null] : objects.Select(o => (Guid?)o.Object.Id).ToArray();
        var pairs = ids.Select(id => new XylExperimentPair(id, item.AssetId)).ToArray();
        var inputs = pairs.Select(pair => _session.EffectiveInputsFor(pair)).ToArray();
        var ports = new Grid { ColumnDefinitions = new("3*,2*"), ColumnSpacing = 6 };
        Place(ports, PortColumn("输入 · 实际来源", item.Model.Parameters.Select(p =>
            InputOverview(p, inputs)), XylExperimentPalette.Object.Accent, XylExperimentPalette.Object.Header), 0, 0);
        Place(ports, PortColumn($"输出 · {item.Model.OutputPorts.Count}", item.Model.OutputPorts.Select(p =>
            $"{p.Name} {p.Unit}"), XylExperimentPalette.Experiment.Accent, XylExperimentPalette.Experiment.Header), 0, 1);
        body.Children.Add(ports);
        if (item.Model.Parameters.Count == 0) return body;
        var details = new StackPanel { Spacing = 3, IsVisible = _inputExpanded.Contains(item.AssetId) };
        var toggle = Disclosure(details.IsVisible, "输入设置（按需）", () =>
        {
            details.IsVisible = !details.IsVisible;
            if (details.IsVisible) _inputExpanded.Add(item.AssetId); else _inputExpanded.Remove(item.AssetId);
            return details.IsVisible;
        });
        body.Children.Add(toggle); body.Children.Add(details);
        var choice = new ComboBox { ItemsSource = objects.Length == 0 ? new[] { "无对象" } : objects.Select(o => o.Object.Name).ToArray(),
            SelectedIndex = Math.Max(0, Array.IndexOf(ids, _inputObjects.GetValueOrDefault(item.AssetId))), MinWidth = 0 };
        var rows = new StackPanel(); details.Children.Add(Label("当前对象 · 仅修改该组合"));
        details.Children.Add(choice); details.Children.Add(rows);
        void Render()
        {
            if (choice.SelectedIndex < 0) return;
            var pair = pairs[choice.SelectedIndex]; _inputObjects[item.AssetId] = pair.ObjectId;
            rows.Children.Clear(); var configured = _session.InputsFor(pair); var effective = _session.EffectiveInputsFor(pair);
            foreach (var p in item.Model.Parameters)
            {
                var source = effective.GetValueOrDefault(p.Name, new XylExperimentInput.Default());
                rows.Children.Add(Label(p.Name + " · " + DescribeInput(source, p) + MatchReason(pair, p, configured.ContainsKey(p.Name), source)));
                rows.Children.Add(ParameterRow(pair, p, configured.GetValueOrDefault(p.Name), source));
            }
        }
        choice.SelectionChanged += (_, _) => Render();
        toggle.Click += (_, _) => { if (details.IsVisible && rows.Children.Count == 0) Render(); };
        if (details.IsVisible) Render();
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