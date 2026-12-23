using Avalonia;
using Avalonia.Controls;
using System.Text.Json;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceCenter
{
    private Control StructuredPreview(ProjectFileNode node, ProjectPreviewKind kind, ref string type)
    {
        ProjectPreviewJson json;
        try { json = ProjectPreviewJson.Read(node.Path); }
        catch (Exception error) when (error is JsonException or InvalidDataException)
        {
            return new StackPanel { Spacing = 12, Children = { PreviewNote($"无法生成结构摘要：{error.Message}"),
                PreviewCode("原始文本 · 只读", ProjectPreviewData.ReadText(node.Path)) } };
        }
        var panel = new StackPanel { Spacing = 12 };
        if (kind == ProjectPreviewKind.Scene) AddSceneSummary(panel, node, json);
        else if (kind == ProjectPreviewKind.Manifest) AddManifestSummary(panel, json);
        else if (json.IsXys) { type = "XYS 实体资源包"; AddXysSummary(panel, json); }
        else AddJsonSummary(panel, node, json);
        panel.Children.Add(PreviewCode("格式化 JSON · 只读", json.Formatted()));
        return panel;
    }

    private static void AddJsonSummary(StackPanel panel, ProjectFileNode node, ProjectPreviewJson json)
    {
        panel.Children.Add(PreviewStats(("根节点", json.RootType),
            (json.Root.ValueKind == JsonValueKind.Array ? "数组元素" : "顶级字段", PreviewCount(json.TopCount)),
            ("文件大小", SizeText(node.Bytes))));
        panel.Children.Add(PreviewSection("结构概览", PreviewNote(json.TopCount == 0 ? "当前根节点为空。" :
            $"根节点：{json.RootType}。格式化只影响预览，不修改源文件。")));
    }

    private static void AddXysSummary(StackPanel panel, ProjectPreviewJson json)
    {
        panel.Children.Add(PreviewStats(("协议", "XYS"), ("版本", json.Field("version")),
            ("实体模板", PreviewCount(json.ArrayCount("templates")))));
        string[] keys = ["types", "properties", "components", "templates"];
        string[] names = ["值类型", "属性", "组件", "实体模板"];
        panel.Children.Add(PreviewSection("资源包结构", PreviewTable("*,*,2*", ["资源分类", "数量", "JSON 字段"],
            keys.Select((key, i) => new[] { names[i], PreviewCount(json.ArrayCount(key)), key }))));
        panel.Children.Add(PreviewNote("按 format 识别 XYS；此页展示文件结构，不代替 XYS 协议校验。"));
    }

    private void AddSceneSummary(StackPanel panel, ProjectFileNode node, ProjectPreviewJson json)
    {
        var resources = _wb.Project.Resources!;
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var links = resources.ReferenceReport.References.Where(r => comparer.Equals(r.SourcePath, node.Path)).ToArray();
        panel.Children.Add(PreviewStats(("场景版本", json.Field("Version")),
            ("实体数量", PreviewCount(json.ArrayCount("Entities"))), ("已识别引用", links.Length.ToString())));
        string[] Row(ProjectReference link)
        {
            string path = link.TargetPath is { } target ? Path.GetRelativePath(resources.Project.RootPath, target) : link.TargetId?.ToString("D") ?? "—";
            string type = link.TargetPath is { } file ? PreviewValue(Path.GetExtension(file).TrimStart('.').ToUpperInvariant()) : "—";
            return [path, type, link.TargetPath is not null && File.Exists(link.TargetPath) ? "路径存在" : "未解析"];
        }
        panel.Children.Add(PreviewSection("场景资源引用", PreviewTable("3*,*,*", ["引用路径 / GUID", "类型", "路径状态"], links.Select(Row))));
        panel.Children.Add(PreviewNote("引用来自 XYA 当前诊断；详细异常见右侧。预览不会加载或切换世界场景。"));
    }

    private static void AddManifestSummary(StackPanel panel, ProjectPreviewJson json)
    {
        panel.Children.Add(PreviewStats(("清单版本", json.Field("version")), ("项目名称", json.Field("name")), ("项目状态", "已打开")));
        panel.Children.Add(PreviewSection("项目清单字段", PreviewTable("*,2*,2*", ["字段", "含义", "当前值"], new string[][]
        {
            ["version", "项目清单协议版本", json.Field("version")], ["id", "项目唯一身份", json.Field("id")],
            ["name", "项目显示名称", json.Field("name")], ["activeSceneId", "活动世界场景", json.Field("activeSceneId")],
            ["description", "项目描述", PreviewValue(json.Field("description"))]
        })));
    }
}