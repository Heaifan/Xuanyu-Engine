using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private Control BuildModelBindingEditor(XyrWorkflowStep step, XyrWorkflowInstruction instruction, bool inspector)
    {
        var model = instruction.ModelInfo!;
        var root = new StackPanel { Spacing = EditorSpacing.InspectorGroupGap - 2 * EditorSpacing.Xs };
        var inputs = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        var outputs = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        var fields = instruction.Parameters.ToDictionary(p => p.Id,
            p => new TextBox { Text = step.Arguments[p.Id], Height = 28 }, StringComparer.Ordinal);
        var comment = new TextBox { Text = step.Comment ?? "", PlaceholderText = "可选" };
        void Apply()
        {
            RequireSourceClean();
            var arguments = fields.ToDictionary(p => p.Key, p => p.Value.Text ?? "", StringComparer.Ordinal);
            _draft.SetDetails(step.Id, arguments, comment.Text);
            RefreshEditor(); Notice("已应用模型绑定。原始公式不变。");
        }
        foreach (var port in model.Inputs)
        {
            var parameter = instruction.Parameters.Single(p => p.Id == "in." + port.Name);
            var box = fields[parameter.Id];
            inputs.Children.Add(BuildModelPortInfo(port.Name, port.DefaultValue.IsBoolean, port.Unit, port.Description));
            inputs.Children.Add(ModelReadOnly("默认值", parameter.DefaultValue));
            inputs.Children.Add(BuildModelInput(step.Id, parameter, box, Apply));
        }
        foreach (var port in model.Outputs)
        {
            var box = fields["out." + port.Name];
            outputs.Children.Add(BuildModelPortInfo(port.Name, port.IsBoolean, port.Unit, port.Description));
            outputs.Children.Add(InspectorField("写入变量", XyrWorkflowChoice.Build(box,
                () => _draft.AssignedNames(instruction.Id), () => Run(Apply), "新建变量")));
        }
        if (model.Inputs.Count == 0) inputs.Children.Add(Hint("该模型没有输入参数。"));
        if (model.Outputs.Count == 0) outputs.Children.Add(Hint("该模型没有输出参数。"));
        if (inspector)
        { _firstInspectorField = fields.Values.FirstOrDefault(); _commentField = comment; }
        root.Children.Add(InspectorGroup($"输入参数（{model.Inputs.Count}）", inputs));
        root.Children.Add(InspectorGroup($"输出参数（{model.Outputs.Count}）", outputs));
        var actions = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        actions.Children.Add(InspectorField("注释", comment));
        var apply = new Button { HorizontalAlignment = HorizontalAlignment.Right };
        EditorToolStyles.Configure(apply, "应用", "M1 1H15V15H1Z M4 8L7 11L12 5");
        apply.Click += (_, _) => Run(Apply); actions.Children.Add(apply);
        foreach (var box in fields.Values.Append(comment)) box.KeyDown += (_, e) =>
        { if (e.Key == Key.Enter) { e.Handled = true; Run(Apply); } };
        actions.Children.Add(Hint("Enter 或应用确认；输入值与原始模型公式独立。"));
        root.Children.Add(actions);
        return root;
    }

    private static Control BuildModelPortInfo(string name, bool boolean, string unit, string description)
    {
        var body = new StackPanel { Spacing = EditorSpacing.Micro };
        var title = Text($"{name} · {(boolean ? "Boolean" : "Float64")}"); title.FontWeight = FontWeight.SemiBold;
        body.Children.Add(title);
        body.Children.Add(Hint($"单位：{(string.IsNullOrWhiteSpace(unit) ? "—" : unit)}"));
        if (!string.IsNullOrWhiteSpace(description)) body.Children.Add(Hint(description));
        return body;
    }
}