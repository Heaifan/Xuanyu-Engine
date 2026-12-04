using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private ProjectResources RequireResources() => Context.Resources ??
        throw new InvalidOperationException("请先打开项目。");

    private string TargetDirectory(ProjectFileNode? target)
    {
        var node = target ?? SelectedNode ?? Snapshot ?? throw new InvalidOperationException("请选择目录。");
        return node.IsDirectory ? node.Path : Path.GetDirectoryName(node.Path)!;
    }

    private ProjectFileNode[] OperationNodes(ProjectFileNode? target)
    {
        ProjectFileNode[] candidates = target is { } item ? [item] :
            _projectTree.SelectedItems?.OfType<TreeViewItem>().Select(i => i.Tag).OfType<ProjectFileNode>().ToArray() ?? [];
        if (candidates.Length == 0 || candidates.Any(n => ReferenceEquals(n, Snapshot) ||
            n.Kind is ProjectResourceKind.ProjectManifest or ProjectResourceKind.IdentityMetadata))
            throw new InvalidOperationException("请选择普通资源或子目录，不能操作项目清单或根目录。");
        return candidates.Where(n => !candidates.Any(p => p.IsDirectory && p.Path != n.Path &&
            IsChildPath(p.Path, n.Path))).ToArray();
    }

    private static bool IsChildPath(string parent, string path)
    {
        string relative = Path.GetRelativePath(parent, path);
        return relative != "." && relative != ".." && !Path.IsPathRooted(relative) &&
            !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    internal Task NewResourceAsync() => RunAsync(() => NewResourceAsync(null));
    private Task NewResourceAsync(ProjectFileNode? target)
    {
        var resources = RequireResources(); string parent = TargetDirectory(target);
        var name = new TextBox { Text = "New.json" };
        ShowPrompt("新建文件", "输入文件名（TXT、MD、JSON、SVG）", name, "创建", () =>
            ApplyFileOperation(resources, () => resources.CreateFile(parent, name.Text ?? "")));
        return Task.CompletedTask;
    }

    private Task RenameResourceAsync(ProjectFileNode? target)
    {
        var resources = RequireResources(); var node = OperationNodes(target).Single();
        var name = new TextBox { Text = node.Name };
        ShowPrompt("重命名", "文件重命名保留原资源身份；请保留正确的扩展名。", name, "确定", () =>
            ApplyFileOperation(resources, () => name.Text == node.Name ? node.Path : resources.Rename(node.Path, name.Text ?? "")));
        return Task.CompletedTask;
    }

    private Task DeleteResourcesAsync(ProjectFileNode? target)
    {
        var resources = RequireResources(); var nodes = OperationNodes(target);
        string names = string.Join("\n", nodes.Take(5).Select(n => Path.GetRelativePath(resources.Project.RootPath, n.Path)));
        if (nodes.Length > 5) names += "\n…";
        ShowPrompt("删除资源", $"永久删除所选 {nodes.Length} 项及其内部文件和身份文件？\n{names}\n删除前检查项目内已支持格式的引用。其他格式、未保存内容尚不在保护范围。此操作不可撤销。", null, "删除", () =>
            ApplyFileOperation(resources, () =>
            {
                resources.DeleteMany(nodes.Select(n => n.Path));
                foreach (var node in nodes) _wb.Log.Write($"[XYA/删除] {node.Path}");
                return null;
            }));
        return Task.CompletedTask;
    }

    private void ApplyFileOperation(ProjectResources resources, Func<string?> action)
    {
        if (!ReferenceEquals(resources, Context.Resources)) throw new InvalidOperationException("当前项目已改变。");
        string? selected = null;
        try { selected = action(); if (selected is not null) _wb.Log.Write($"[XYA/资源] {selected}"); }
        finally
        {
            ShowProjectTree(resources.Project, true);
            if (selected is not null) RevealOperationResult(selected);
        }
    }
}