using Avalonia.Controls;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylCompositePanel
{
    private void BuildSteps()
    {
        var body = new StackPanel();
        for (int i = 0; i < Definition.Steps.Count; i++)
        {
            var step = Definition.Steps[i]; var model = _models[step.Id];
            var card = new StackPanel { Spacing = EditorSpacing.Micro, Margin = new Avalonia.Thickness(EditorSpacing.Xs) };
            string[] path = ["steps", i.ToString()];
            card.Children.Add(Selectable([..path, "name"], Row(step.Name, Button("移除", () => RemoveStep(step.Id)))));
            if (step.InlineFormula is { } formula)
                card.Children.Add(Selectable([..path, "inlineFormula", "outputs", "0", "expression"],
                    new TextBlock { Text = "fx  " + formula.Outputs[0].Expression, FontSize = 11, TextWrapping = Avalonia.Media.TextWrapping.Wrap }));
            else
                card.Children.Add(Selectable([..path, "modelId"], new TextBlock { Text = step.ModelId.ToString(), FontSize = 11 }));
            foreach (var parameter in model.Parameters)
            {
                var binding = step.Bindings.FirstOrDefault(b => b.ParameterName == parameter.Name);
                int index = Array.FindIndex(step.Bindings.ToArray(), b => b.ParameterName == parameter.Name);
                string source = binding is null ? "默认值 " + XylEditRow.FormatValue(parameter.DefaultValue) : SourceName(binding.Source);
                card.Children.Add(Selectable(index < 0 ? [..path, "bindings"] : [..path, "bindings", index.ToString()],
                    Row($"输入 · {parameter.Name}  ←  {source}", Button("连接…", () => EditBinding(step, parameter)),
                        Button("断开", () => Disconnect(step.Id, parameter.Name)))));
            }
            foreach (var output in model.OutputPorts)
                card.Children.Add(new TextBlock { Text = $"输出 · {output.Name}  ({(output.IsBoolean ? "boolean" : "float64")})", Margin = new Avalonia.Thickness(EditorSpacing.Md, 0) });
            string kind = step.InlineFormula is null ? "子模型实例 " : "自由公式 ";
            body.Children.Add(Section(kind + (i + 1), null, card));
        }
        _rows.Children.Add(Section("子模型装配", Button("引用模型…", AddStep), body));
    }
    private void AddStep()
    {
        RequireSource();
        var resources = ResourcesOfModel;
        var paths = resources.XylModelFiles().Where(p => resources.ReadIdentity(p) != _session.AssetId || _session.AssetId is null).ToArray();
        if (paths.Length == 0) throw new InvalidOperationException("请先保存至少一个可引用的模型资产。");
        var choices = EditorPropertyChoices.Choice(paths.Select(p => Path.GetRelativePath(resources.Project.RootPath, p)), 0, 340);
        _dialog("引用项目内模型", choices, () =>
        {
            RequireSource(); var path = paths[choices.SelectedIndex]; var (id, _) = resources.OpenXylModel(path);
            _session.AddStep(resources, id, Path.GetFileNameWithoutExtension(path)); Refresh(true);
        });
    }
    private void RemoveStep(Guid id) { RequireSource(); _session.RemoveStep(ResourcesOfModel, id); Refresh(true); }
    private void Disconnect(Guid id, string name)
    { RequireSource(); _session.SetBinding(ResourcesOfModel, id, name, null); Refresh(true); }
    private void EditBinding(XylCompositeStep step, XylModelParameter parameter)
    {
        RequireSource();
        PickSource("连接输入 · " + parameter.Name, parameter.DefaultValue.IsBoolean, step.Id, source =>
        { RequireSource(); _session.SetBinding(ResourcesOfModel, step.Id, parameter.Name, source); Refresh(true); });
    }
}