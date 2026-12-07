using Avalonia.Controls;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylCompositePanel
{
    private string SourceName(XylCompositeSource source)
    {
        if (source.StepId is not Guid id) return "输入 / " + source.Name;
        int index = Array.FindIndex(Definition.Steps.ToArray(), s => s.Id == id);
        return index < 0 ? "缺失实例 / " + source.Name : $"{index + 1} · {Definition.Steps[index].Name} / {source.Name}";
    }
    private IEnumerable<(XylCompositeSource Source, bool Boolean)> Sources()
    {
        foreach (var p in Definition.Parameters) yield return (new(null, p.Name), p.DefaultValue.IsBoolean);
        foreach (var step in Definition.Steps)
            foreach (var port in _models[step.ModelId].OutputPorts) yield return (new(step.Id, port.Name), port.IsBoolean);
    }
    private void PickSource(string title, bool? boolean, Guid? exclude, Action<XylCompositeSource> accept)
    {
        var choices = Sources().Where(s => (exclude is null || s.Source.StepId != exclude) &&
            (boolean is null || s.Boolean == boolean.Value)).ToArray();
        if (choices.Length == 0) throw new InvalidOperationException("没有可连接的兼容输出端口。");
        var picker = EditorPropertyChoices.Choice(choices.Select(s => SourceName(s.Source)), 0, 320);
        _dialog(title, picker, () => accept(choices[picker.SelectedIndex].Source));
    }
    private void BuildOutputs()
    {
        var body = new StackPanel();
        for (int i = 0; i < Definition.Outputs.Count; i++)
        {
            var o = Definition.Outputs[i];
            body.Children.Add(Selectable(["outputs", i.ToString(), "source"], Row($"{o.Name}  ←  {SourceName(o.Source)}",
                Button("换线…", () => ChangeOutput(o)), Button("删除", () => RemoveOutput(o.Name)))));
        }
        _rows.Children.Add(Section("复合模型输出", Button("添加输出…", AddOutput), body));
    }
    private void AddOutput()
    {
        RequireSource(); string name = NextName("y");
        PickSource("添加输出 · " + name, null, null, source =>
        { RequireSource(); _session.SetOutput(ResourcesOfModel, new(name, source)); Refresh(true); });
    }
    private void ChangeOutput(XylCompositeOutput output)
    {
        RequireSource();
        PickSource("更换输出来源 · " + output.Name, null, null, source =>
        { RequireSource(); _session.SetOutput(ResourcesOfModel, output with { Source = source }); Refresh(true); });
    }
    private void RemoveOutput(string name)
    { RequireSource(); _session.RemoveOutput(ResourcesOfModel, name); Refresh(true); }
}