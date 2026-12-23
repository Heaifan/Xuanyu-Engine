using Avalonia;
using Avalonia.Controls;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control XylObjectPreview(ProjectFileNode node)
    {
        var item = XylExperimentJson.DeserializeObject(System.IO.File.ReadAllText(node.Path));
        if (item.XysTemplateId is Guid source)
            return PreviewSection("XYS 绑定对象", Detail("来源 GUID：" + source.ToString("D") + "\n打开 XYL 对象工作台查看最新组件与属性。"));
        var types = item.Properties.Select(p => p.Value.IsBoolean ? "boolean" : "float64").Distinct();
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(PreviewStats(("对象名称", item.Name), ("属性数量", item.Properties.Count.ToString()),
            ("数值类型", PreviewValue(string.Join(" / ", types)))));
        panel.Children.Add(PreviewSection($"属性数据 · {item.Properties.Count} 项 · 只读",
            PreviewTable("2*,*,*,*", ["名称", "数值", "单位", "类型"], item.Properties.Select(p => new[]
            { p.Name, XylEditRow.FormatValue(p.Value), PreviewValue(p.Unit), p.Value.IsBoolean ? "boolean" : "float64" }))));
        panel.Children.Add(PreviewSection("对象描述", new Border { Padding = new Thickness(10),
            Child = Detail(string.IsNullOrWhiteSpace(item.Description) ? "未填写描述" : item.Description) }));
        panel.Children.Add(PreviewSection("对象身份", PreviewTable("*,3*", ["字段", "内容"], new string[][]
        { ["资产文件名", node.Name], ["对象名称", item.Name], ["内部对象 GUID", item.Id.ToString("D")] })));
        panel.Children.Add(PreviewNote("专业编辑：双击资源树中的对象文件，进入 XYL 对象工作区。"));
        return panel;
    }
}