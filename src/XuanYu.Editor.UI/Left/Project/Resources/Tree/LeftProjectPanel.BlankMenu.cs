using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal void OpenBlankResourceMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (e.Handled || sender is not Control anchor || !e.TryGetPosition(anchor, out _)) return;
        if (e.Source is Control source && (source is TreeViewItem ||
            source.GetVisualAncestors().OfType<TreeViewItem>().Any())) return;
        // 树节点继续走原菜单；空白处不继承选中节点的删除等操作。
        e.Handled = true;
        if (Context.Resources is null || _wb.IsSimulating || Snapshot is not { } root) return;
        var target = SelectedNode is { IsDirectory: true } selected ? selected :
            _scope == ProjectResourceScope.All ? root : root.Children.FirstOrDefault(n =>
                n.IsDirectory && n.Name.Equals(_scope.ToString(), StringComparison.OrdinalIgnoreCase)) ?? root;
        var menu = new ContextMenu();
        MenuItem Item(string title, Func<Task> action) => ProjectMenuItem(title, () => RunAsync(action));
        menu.Items.Add(Item("新建文件夹", () => CreateFolderAsync(target)));
        menu.Items.Add(Item("新建文件", () => NewResourceAsync(target)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("导入文件", () => ImportResourcesAsync(target)));
        menu.Items.Add(Item("导入文件夹", () => ImportDirectoryAsync(target)));
        if (_resourceClipboard.Count > 0) menu.Items.Add(Item("粘贴    Ctrl+V", () => PasteResourcesAsync(target)));
        menu.Items.Add(new Separator());
        menu.Items.Add(ProjectMenuItem("刷新资源", RefreshProjectAsync));
        menu.Items.Add(ProjectMenuItem("打开项目目录", ShowProjectDirectoryAsync));
        menu.Open(anchor);
    }
}