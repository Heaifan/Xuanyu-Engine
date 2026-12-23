using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class ProjectResourceDock
{
    private readonly ScrollViewer _libraryScroll = new() { IsVisible = false };
    private ResourceBrowserTree _libraryTree = null!;
    private int _assetCount;

    private void BindLibrary()
    {
        _libraryTree = new ResourceBrowserTree(_commands.OpenLibraryFile);
        _libraryScroll.Content = _libraryTree;
        _libraryTree.ResourceMenuFactory = node =>
        {
            var menu = _commands.BuildResourceMenu(node, _commands.OpenLibraryFile, true);
            var locate = new MenuItem { Header = "在项目中定位" };
            locate.Click += (_, _) => { SelectLibraryPage(0); _commands.LocateToolResource(node.Path); };
            menu.Items.Insert(0, locate);
            return menu;
        };
        _libraryTree.BindResourceRow = (row, target) =>
        {
            _commands.BindBrowserRow(row, target);
            row.PointerPressed += (_, _) => _commands.SelectBrowserFile(target.Path);
        };
        _commands.BindBrowserDragSurface(_libraryTree);
        _libraryTree.KeyDown += async (_, e) => await _commands.HandleBrowserResourceKey(_libraryTree.SelectedTarget, e);
    }

    private void RefreshLibrary(string query)
    {
        var snapshot = _commands.Snapshot;
        var entries = snapshot?.Descendants().Where(n => IncludeAsset(n) &&
            (n.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             Path.GetRelativePath(snapshot.Path, n.Path).Contains(query, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(n => n.Name, StringComparer.OrdinalIgnoreCase).ToArray() ?? [];
        _assetCount = entries.Length;
        var roots = entries.GroupBy(n => n.Kind).OrderBy(g => g.Key).Select(group =>
        {
            var root = _libraryTree.FolderNode(group.Key.ToString(), $"{ProjectResourceTypes.Label(group.Key)} ({group.Count()})");
            foreach (var node in group) root.Children.Add(_libraryTree.FileNode(node, node.Name, node.Path));
            return root;
        });
        _libraryTree.Replace(roots, query);
    }

    private bool IncludeAsset(ProjectFileNode node) => _scope switch
    {
        ProjectResourceScope.Workflow => node.Kind == ProjectResourceKind.XyrWorkflow,
        ProjectResourceScope.Graphics => node.Kind == ProjectResourceKind.Vector && _commands.GraphicPathVisible(node.Path),
        _ => ProjectResourceTypes.CanRegister(node.Kind)
    };
}
