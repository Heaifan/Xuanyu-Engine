using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XylResourceBrowser
{
    internal void Resume()
    {
        if (_active) return;
        _active = true; _commands.ResourceFilesChanged += Reload;
        _commands.XylBrowserLocation = Locate;
        _commands.XylFileOperationGuard = _guard;
        Reload();
    }

    internal void Suspend()
    {
        if (!_active) return;
        _active = false; _commands.ResourceFilesChanged -= Reload;
        _commands.XylBrowserLocation = null;
        if (_commands.XylFileOperationGuard == _guard) _commands.XylFileOperationGuard = null;
    }

    internal void End() => Suspend();

    private void BindTree(ResourceBrowserTree tree, int page)
    {
        tree.ResourceMenuFactory = node =>
        {
            var menu = _commands.BuildResourceMenu(node, Open);
            if (!node.IsDirectory)
            {
                var locate = new MenuItem { Header = "在另一视图中定位" };
                locate.Click += (_, _) => { SelectPage(1 - page); Locate(node.Path); };
                menu.Items.Insert(0, locate);
            }
            return menu;
        };
        tree.BindResourceRow = _commands.BindBrowserRow;
        _commands.BindBrowserDragSurface(tree);
        tree.KeyDown += async (_, e) => await _commands.HandleBrowserResourceKey(tree.SelectedTarget, e);
    }

    private void Open(string path)
    {
        var node = _catalog?.Assets.FirstOrDefault(n => n.Path == path);
        if (node is not null) _commands.OpenXylBrowserResource(node);
    }

    private void Locate(string path)
    {
        Reload();
        if (_catalog is not { } catalog) return;
        if (!catalog.Assets.Any(n => n.Path == path)) return;
        _search.Text = ""; _trees[_page].SelectFile(path, true);
    }

    private ProjectFileNode? CreationTarget()
    {
        var node = _trees[_page].SelectedTarget;
        if (node is { IsDirectory: true }) return node;
        return _catalog?.Root.Descendants().FirstOrDefault(n => n.IsDirectory && node is not null &&
            n.Path == Path.GetDirectoryName(node.Path)) ?? _catalog?.Root;
    }

    private void ShowCreation()
    {
        if (CreationTarget() is { } target) _commands.OpenBrowserCreationMenu(_tabs[_page], target);
    }

    private void BlankMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (_page != 0 || e.Handled || e.Source is not Control source ||
            source is ResourceBrowserTreeRow || source.GetVisualAncestors().OfType<ResourceBrowserTreeRow>().Any()) return;
        if (CreationTarget() is { } target) _commands.OpenBrowserBlankMenu(_scroll, e, target);
    }
}