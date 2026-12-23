using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XylResourceBrowser
{
    private void Render()
    {
        if (_catalog is not { } catalog) return;
        string query = (_search.Text ?? "").Trim();
        var matches = catalog.Assets.Where(n => n.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            (_page == 0 && n.Path.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
            catalog.Identities.TryGetValue(n.Path, out var id) && id.ToString("D").Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
        var tree = _trees[_page];
        if (_page == 1) tree.Replace(Groups(tree, matches), query);
        else
        {
            var all = catalog.Assets.ToDictionary(n => n.Path, StringComparer.Ordinal);
            var visible = matches.Select(n => n.Path).ToHashSet(StringComparer.Ordinal);
            var branches = catalog.ProjectBranches(visible.Contains).ToDictionary(b => b.Path,
                b => Dependency(b, b.Path, all), StringComparer.Ordinal);
            var root = tree.ProjectNode(catalog.Root, branches,
                n => query.Length == 0 && _resources.ResolveFolderBinding(n.Path) == FolderSystem.Xyl, n => n.IsDirectory ? -1 : 4)
                ?? new ResourceBrowserTree.Node(catalog.Root.Path, catalog.Root.Name, null, null, "", []) { Target = catalog.Root };
            root.Expanded = true; tree.Replace([root], query);
        }
        var issues = catalog.References.Issues.Where(i => catalog.Assets.Any(n => n.Path == i.Path)).ToArray();
        _count.Text = $"{matches.Length} 项 XYL 资产" + (issues.Length == 0 ? "" : $" · {issues.Length} 项引用/身份异常");
        ToolTip.SetTip(_count, string.Join("\n", issues.Select(i => i.Path + "：" + i.Message)));
    }

    private IEnumerable<ResourceBrowserTree.Node> Groups(ResourceBrowserTree tree, ProjectFileNode[] assets)
    {
        foreach (var (key, label, values) in new (string, string, IEnumerable<ProjectFileNode>)[]
        {
            ("objects", "对象库", assets.Where(n => n.Kind == ProjectResourceKind.XylObject)),
            ("models", "模型库", assets.Where(n => ProjectResourceTypes.IsXylModel(n.Kind))),
            ("experiments", "实验库", assets.Where(n => n.Kind == ProjectResourceKind.XylExperiment))
        })
        {
            var items = values.OrderBy(n => n.Name, StringComparer.OrdinalIgnoreCase).ToArray();
            var group = tree.FolderNode(key, $"{label} ({items.Length})");
            foreach (var item in items) group.Children.Add(tree.FileNode(item, Label(item), Tip(item)));
            yield return group;
        }
    }

    private ResourceBrowserTree.Node Dependency(ProjectDependencyTree.Branch branch,
        string key, IReadOnlyDictionary<string, ProjectFileNode> files, bool sourceOnly = false)
    {
        var file = files[branch.Path];
        string label = sourceOnly ? "来源 · " + Label(file) : Label(file);
        string tip = sourceOnly ? Tip(file) + "\n实验快照来源（非运行依赖）" : Tip(file);
        return new(key, label, file.Path, file, tip,
            branch.Children.Select(b => Dependency(b, key + "|" + b.Path, files,
                file.Kind == ProjectResourceKind.XylExperiment)).ToList()) { Expanded = true };
    }

    private string Tip(ProjectFileNode file) => _catalog!.Identities.TryGetValue(file.Path, out var id)
        ? file.Path + "\nGUID: " + id.ToString("D") : file.Path;
    private static string Label(ProjectFileNode file) => Path.GetFileNameWithoutExtension(file.Name);
}