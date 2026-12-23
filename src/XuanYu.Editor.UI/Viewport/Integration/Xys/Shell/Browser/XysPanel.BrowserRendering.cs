using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void RenderBrowser(string query)
    {
        var catalog = _browserCatalog!;
        var entries = catalog.ForLibrary(_independent?.Asset, _path).ToArray();
        var projectMatches = entries.Where(e => XysBrowserCatalog.Matches(e, query, false)).ToArray();
        var libraryMatches = entries.Where(e => XysBrowserCatalog.Matches(e, query, true)).ToArray();
        if (_libraryPage)
            _assetTree!.Replace(LibraryGroups(libraryMatches), query);
        else
        {
            var visible = ProjectBranches(entries, projectMatches);
            var root = _projectTree!.ProjectNode(catalog.Root, visible, node => query.Length == 0 &&
                node.Path != catalog.Root.Path && _browserStorage!.ResolveFolderBinding(node.Path) == FolderSystem.Xys, ProjectOrder) ??
                new ResourceBrowserTree.Node(catalog.Root.Path, catalog.Root.Name, null, null, "", []) { Target = catalog.Root };
            root.Expanded = true; _projectTree.Replace([root], query);
        }
        if (_browserCurrentPath != _path)
        {
            _browserCurrentPath = _path;
            if (HasIndependentAsset && _path is not null)
                (_libraryPage ? _assetTree : _projectTree)!.SelectFile(_path, true);
        }
        _resourceCount.Text = _libraryPage ? $"{libraryMatches.Length} 项独立资产" : $"{projectMatches.Length} 个 XYS 文件";
    }

    private IEnumerable<ResourceBrowserTree.Node> LibraryGroups(XysBrowserCatalog.Entry[] entries)
    {
        var tree = _assetTree!;
        ResourceBrowserTree.Node Group(string key, string label, IEnumerable<XysBrowserCatalog.Entry> values)
        {
            var items = values.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToArray();
            var group = tree.FolderNode(key, $"{label} ({items.Length})");
            foreach (var entry in items)
                group.Children.Add(tree.FileNode(entry.File, entry.Name, entry.File.Path));
            return group;
        }
        yield return Group("property", "属性库", entries.Where(e => e.Kind == "property"));
        yield return Group("component", "组件库", entries.Where(e => e.Kind == "component"));
        var templates = entries.Where(e => e.Kind == "template").ToArray();
        var entity = tree.FolderNode("template", $"实体库 ({templates.Length})");
        entity.Children.Add(Group("base", "基础模板", templates.Where(e => !e.Composite)));
        entity.Children.Add(Group("composite", "复合模板", templates.Where(e => e.Composite)));
        yield return entity;
        yield return Group("valueType", "值类型库", entries.Where(e => e.Kind == "valueType"));
        if (entries.Any(e => e.Kind == "unreadable"))
            yield return Group("unreadable", "无法读取", entries.Where(e => e.Kind == "unreadable"));
    }
    private static int ProjectOrder(ProjectFileNode node) => node.IsDirectory ? -1 : node.AssetKind switch
    {
        ProjectAssetKind.XysTemplate => 0,
        ProjectAssetKind.XysComponent => 1,
        ProjectAssetKind.XysProperty => 2,
        ProjectAssetKind.XysValueType => 3,
        _ => 4
    };
}