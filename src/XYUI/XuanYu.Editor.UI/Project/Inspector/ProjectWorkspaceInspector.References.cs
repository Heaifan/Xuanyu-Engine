using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class ProjectWorkspaceInspector
{
    private void AddReferences(ProjectFileNode node, bool isRoot)
    {
        var resources = _wb.Project.Resources!; var report = resources.ReferenceReport;
        string Relative(string path) => Path.GetRelativePath(resources.Project.RootPath, path);
        if (isRoot)
        {
            var summary = new RightPropertyGroup("资源诊断");
            summary.AddText("已识别引用", report.References.Count.ToString());
            summary.AddText("异常", report.Issues.Count.ToString());
            summary.AddText("未发现引用", report.Unreferenced.Count.ToString());
            summary.AddText("范围", "SVG / XYS / 场景");
            _body.Children.Add(summary);
            AddIssues(report.Issues.Take(10).ToArray(), Relative, report.Issues.Count > 10);
            _body.Children.Add(Note("未发现引用不代表无用资源；诊断仅覆盖项目内已保存的支持格式。"));
            return;
        }
        if (node.IsDirectory || !ProjectResourceTypes.CanRegister(node.Kind)) return;
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var outgoing = report.References.Where(r => comparer.Equals(r.SourcePath, node.Path)).ToArray();
        var incoming = report.References.Where(r => comparer.Equals(r.TargetPath, node.Path)).ToArray();
        var references = new RightPropertyGroup($"引用资源 ({outgoing.Length})");
        foreach (var link in outgoing)
            references.AddText(link.LegacyPath ? "路径" : "GUID", link.TargetPath is { } path ? Relative(path) : link.TargetId?.ToString("D") ?? "无法解析");
        if (outgoing.Length == 0) references.AddText("状态", "未发现引用");
        _body.Children.Add(references);
        var referenced = new RightPropertyGroup($"被引用 ({incoming.Length})");
        foreach (var link in incoming) referenced.AddText("来源", Relative(link.SourcePath));
        if (incoming.Length == 0) referenced.AddText("状态", "未发现引用");
        _body.Children.Add(referenced);
        AddIssues(report.Issues.Where(i => comparer.Equals(i.Path, node.Path)).ToArray(), Relative, false);
    }

    private void AddIssues(ProjectReferenceIssue[] issues, Func<string, string> relative, bool more)
    {
        if (issues.Length == 0) return;
        var group = new RightPropertyGroup("引用 / 身份异常");
        foreach (var issue in issues) group.AddText(relative(issue.Path), issue.Message);
        _body.Children.Add(group);
        _body.Children.Add(Note(more ? "仅展示前 10 项；刷新后日志包含完整诊断。" : "刷新后日志包含完整诊断。"));
    }
}