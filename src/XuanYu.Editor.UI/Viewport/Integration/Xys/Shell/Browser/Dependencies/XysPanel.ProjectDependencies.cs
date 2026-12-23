using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private IReadOnlyDictionary<string, ResourceBrowserTree.Node> ProjectBranches(
        XysBrowserCatalog.Entry[] entries, XysBrowserCatalog.Entry[] matches)
    {
        var catalog = entries.ToDictionary(e => e.File.Path, StringComparer.Ordinal);
        var visible = matches.Select(e => e.File.Path).ToHashSet(StringComparer.Ordinal);
        var tree = XysProjectDependencies.Create(entries.Select(e =>
            new XysProjectDependencies.Asset(e.File.Path, e.Identity, e.Document)));
        return tree.Build(visible.Contains).ToDictionary(b => b.Path,
            b => DependencyNode(b, b.Path, catalog), StringComparer.Ordinal);
    }

    private static ResourceBrowserTree.Node DependencyNode(ProjectDependencyTree.Branch branch,
        string key, IReadOnlyDictionary<string, XysBrowserCatalog.Entry> catalog)
    {
        var entry = catalog[branch.Path];
        var children = branch.Children.Select(child =>
            DependencyNode(child, key + "|" + child.Path, catalog)).ToList();
        return new(key, entry.Name, branch.Path, entry.File, branch.Path, children)
        {
            Expanded = true
        };
    }
}