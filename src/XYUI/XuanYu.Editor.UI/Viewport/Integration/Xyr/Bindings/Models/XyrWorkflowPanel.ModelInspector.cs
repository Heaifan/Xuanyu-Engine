using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private void BuildModelInspector(XyrWorkflowStep step, XyrWorkflowInstruction instruction)
    {
        var model = instruction.ModelInfo!;
        var info = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        info.Children.Add(ModelReadOnly("模型名称", instruction.DisplayName));
        info.Children.Add(ModelReadOnly("模型类型", model.Kind));
        info.Children.Add(ModelReadOnly("资产路径", model.AssetPath ?? "—"));
        info.Children.Add(ModelReadOnly("资产 GUID", model.AssetId.ToString("D")));
        if (!string.IsNullOrWhiteSpace(model.Description))
            info.Children.Add(ModelReadOnly("模型描述", model.Description));
        _inspector.Children.Add(InspectorGroup("模型信息", info));
        _inspector.Children.Add(BuildModelFormulaGroup(model));
        _inspector.Children.Add(BuildModelBindingEditor(step, instruction, true));
    }

    private static Control BuildModelFormulaGroup(XyrModelPresentation model)
    {
        var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        body.Children.Add(Hint("原始定义 · 只读 · 请在 XYL 编辑"));
        if (model.Formulas.Count == 0) body.Children.Add(Hint(model.References.Count > 0
            ? "无独立公式，查看下方模型调用关系。" : "当前模型未提供可展示的原始公式。"));
        foreach (string formula in model.Formulas)
            body.Children.Add(new TextBox { Text = formula, IsReadOnly = true,
                TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, Foreground = ModelColor });
        if (model.References.Count > 0)
        {
            var references = new StackPanel { Spacing = EditorSpacing.InspectorRowGap };
            foreach (string reference in model.References) references.Children.Add(ModelReadOnly("", reference));
            body.Children.Add(InspectorGroup("模型调用与连接", references));
        }
        return InspectorGroup($"模型公式（{model.Formulas.Count}）", body);
    }

    private static Control ModelReadOnly(string label, string value)
    {
        var text = Text(value); text.TextWrapping = TextWrapping.Wrap;
        text.FontSize = 12;
        return string.IsNullOrEmpty(label) ? text : InspectorField(label, text);
    }
}