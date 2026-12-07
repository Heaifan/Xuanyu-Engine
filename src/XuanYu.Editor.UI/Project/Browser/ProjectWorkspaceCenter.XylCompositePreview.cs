using Avalonia.Controls;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control XylCompositePreview(ProjectFileNode node)
    {
        var model = XylCompositeJson.DeserializeDefinition(File.ReadAllText(node.Path));
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(PreviewStats(("模型名称", model.Name), ("输入参数", model.Parameters.Count.ToString()), ("计算节点", model.Steps.Count.ToString()), ("输出", model.Outputs.Count.ToString())));
        panel.Children.Add(PreviewSection("计算节点", PreviewTable("*,2*,*", ["名称", "模型 GUID / 公式", "连接数"],
            model.Steps.Select(s => new[] { s.Name, s.InlineFormula is { } formula ? "fx  " + string.Join("; ", formula.Outputs.Select(o => o.Expression)) : s.ModelId.ToString(), s.Bindings.Count.ToString() }))));
        panel.Children.Add(PreviewSection("输出", PreviewTable("*,2*", ["名称", "来源端口"], model.Outputs.Select(o => new[] { o.Name, o.Source.Name }))));
        panel.Children.Add(PreviewSection("模型描述", Detail(PreviewValue(model.Description))));
        panel.Children.Add(PreviewNote("双击资源树中的复合模型，进入 XYL 装配工作区。"));
        return panel;
    }
}