using Avalonia.Controls;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control XylModelPreview(ProjectFileNode node)
    {
        var model = XylModelJson.Deserialize(File.ReadAllText(node.Path)).Definition;
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(PreviewStats(("模型名称", model.Name), ("输入参数", model.Parameters.Count.ToString()),
            ("输出表达式", model.Outputs.Count.ToString())));
        panel.Children.Add(PreviewSection("输入参数", PreviewTable("*,*,*,*", ["标识符", "默认值", "单位", "类型"],
            model.Parameters.Select(p => new[] { p.Name, XylEditRow.FormatValue(p.DefaultValue), PreviewValue(p.Unit),
                p.DefaultValue.IsBoolean ? "boolean" : "float64" }))));
        panel.Children.Add(PreviewSection("输出表达式", PreviewTable("*,2*,*,*", ["标识符", "表达式", "单位", "类型"],
            model.Outputs.Select(o => new[] { o.Name, o.Expression, PreviewValue(o.Unit), o.IsBoolean ? "boolean" : "float64" }))));
        panel.Children.Add(PreviewSection("模型描述", Detail(PreviewValue(model.Description))));
        panel.Children.Add(PreviewNote("双击资源树中的基础模型，进入 XYL 模型工作区。"));
        return panel;
    }
}