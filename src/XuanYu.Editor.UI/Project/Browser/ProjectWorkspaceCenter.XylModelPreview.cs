using Avalonia.Controls;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control XylModelPreview(ProjectFileNode node)
    {
        string source = File.ReadAllText(node.Path);
        var model = XylMathModelJson.ReadIfUnified(source);
        if (model is null)
        {
            var basic = XylModelJson.Deserialize(source).Definition;
            model = new(basic.Name, basic.Parameters, basic.Outputs,
                basic.Outputs.Select(o => o.Name).ToArray(), new Dictionary<string, Guid>(), basic.Description);
        }
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(PreviewStats(("模型名称", model.Name), ("输入参数", model.Inputs.Count.ToString()),
            ("公式", model.Formulas.Count.ToString()), ("输出", model.Outputs.Count.ToString())));
        panel.Children.Add(PreviewSection("输入参数", PreviewTable("*,*,*,*", ["标识符", "默认值", "单位", "类型"],
            model.Inputs.Select(p => new[] { p.Name, XylEditRow.FormatValue(p.DefaultValue), PreviewValue(p.Unit),
                p.DefaultValue.IsBoolean ? "boolean" : "float64" }))));
        panel.Children.Add(PreviewSection("公式", PreviewTable("*,2*,*,*", ["标识符", "表达式", "单位", "类型"],
            model.Formulas.Select(o => new[] { o.Name, o.Expression, PreviewValue(o.Unit), o.IsBoolean ? "boolean" : "float64" }))));
        panel.Children.Add(PreviewSection("公开输出", Detail(PreviewValue(string.Join(" · ", model.Outputs)))));
        if (model.References.Count > 0)
            panel.Children.Add(PreviewSection("模型引用", PreviewTable("*,2*", ["别名", "模型 GUID"],
                model.References.Select(r => new[] { r.Key, r.Value.ToString("D") }))));
        panel.Children.Add(PreviewSection("模型描述", Detail(PreviewValue(model.Description))));
        return panel;
    }
}