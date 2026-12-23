namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public void DeleteMany(IEnumerable<string> sources)
    {
        var paths = sources.Select(EntryPath).Distinct(ResourcePathComparer).ToArray();
        var roots = paths.Where(path => !paths.Any(other => !SamePath(other, path) && Inside(other, path))).ToArray();
        foreach (string path in roots)
        {
            if (Directory.Exists(path)) _ = InspectTree(path).ToArray();
            else
            {
                string meta = AssetIdentityFile.Sidecar(path);
                if (File.Exists(meta) && (File.GetAttributes(meta) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("身份文件不支持文件系统链接入口。");
            }
        }
        RequireDeletion(roots);
        foreach (string path in roots)
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
            else { File.Delete(path); File.Delete(AssetIdentityFile.Sidecar(path)); }
        }
    }

    private void RequireDeletion(string[] paths)
    {
        if (paths.Length == 0) return;
        bool Selected(string path) => paths.Any(root => Inside(root, path));
        var report = InspectReferences();
        RequireIndependentXysDeletion(paths, report);
        if (Project.Manifest.ActiveSceneId is Guid active && report.Find(active) is { } scene && Selected(scene))
            throw new InvalidOperationException("当前场景正在使用，请先切换至其他场景再删除。");
        if (SceneAssetInUse is { } inUse && report.Identities.Any(p => p.Value.Any(Selected) && inUse(p.Key)))
            throw new InvalidOperationException("当前世界仍在使用所选图形资产，请先解除实例引用。");
        var issue = report.Issues.FirstOrDefault(i =>
            (i.Kind == ProjectReferenceIssueKind.Read && !Selected(i.Path)) ||
            (i.Kind == ProjectReferenceIssueKind.Identity && Selected(i.Path)));
        if (issue is not null)
            throw new InvalidOperationException($"无法确认删除安全：{issue.Path}：{issue.Message}");
        var link = report.References.FirstOrDefault(r => !Selected(r.SourcePath) &&
            r.TargetPath is { } target && Selected(target));
        if (link is not null)
            throw new InvalidOperationException($"资源仍被引用：{link.SourcePath} → {link.TargetPath}。请先解除引用。");
    }

    private void RequireReferenceMove(string source, string target)
    {
        var report = InspectReferences();
        if (!Directory.Exists(source) && Project.Manifest.ActiveSceneId is Guid active &&
            report.Find(active) is { } scene && SamePath(source, scene) &&
            ProjectFileFormats.CanonicalExtension(target) != ProjectFileFormats.SceneExtension)
            throw new InvalidOperationException("活动场景必须保留 .xyscn 扩展名。");
        var link = report.References.FirstOrDefault(r => r.LegacyPath &&
            ((r.TargetPath is { } path && Inside(source, path)) ||
             (Inside(source, r.SourcePath) && (Directory.Exists(source) ||
                !SamePath(Path.GetDirectoryName(source)!, Path.GetDirectoryName(target)!)))));
        if (link is not null)
            throw new InvalidOperationException($"旧场景使用 SVG 路径引用：{link.SourcePath}。请先转换为 GUID 引用再移动。");
        if (!Directory.Exists(source) && ProjectFileFormats.CanonicalExtension(source) != ProjectFileFormats.CanonicalExtension(target) &&
            report.References.Any(r => r.TargetPath is { } path && SamePath(source, path)))
            throw new InvalidOperationException("被引用资源不能改变文件格式。");
    }
}