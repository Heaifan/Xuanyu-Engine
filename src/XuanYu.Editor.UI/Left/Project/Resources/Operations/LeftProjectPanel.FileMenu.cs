using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal ContextMenu BuildResourceMenu(ProjectFileNode? target = null)
    {
        MenuItem Item(string title, Func<Task> action) => ProjectMenuItem(title, () => RunAsync(action));
        var open = Item("在专业工具中打开", () =>
        {
            var node = target ?? SelectedNode;
            if (node is not null && CanOpenToolResource(node)) ToolResourceOpenRequested?.Invoke(node.Path);
            return Task.CompletedTask;
        });
        var create = Item("新建文件夹", () => CreateFolderAsync(target));
        var file = Item("新建文件", () => NewResourceAsync(target));
        var import = Item("导入文件", () => ImportResourcesAsync(target));
        var importDirectory = Item("导入文件夹", () => ImportDirectoryAsync(target));
        var rename = Item("重命名    F2", () => RenameResourceAsync(target));
        var cut = Item("剪切    Ctrl+X", () => CopyResourcesAsync(target, true));
        var copy = Item("复制    Ctrl+C", () => CopyResourcesAsync(target, false));
        var paste = Item("粘贴    Ctrl+V", () => PasteResourcesAsync(target));
        var move = Item("移动到…", () => MoveResourcesAsync(target));
        var export = Item("导出原文件", () => ExportResourcesAsync(target));
        var delete = Item("删除    Del", () => DeleteResourcesAsync(target));
        var append = Item("追加初始化资源…", AppendStarterAsync);
        var menu = new ContextMenu { ItemsSource = new object[] { open, create, file, import, importDirectory, append, new Separator(),
            rename, cut, copy, paste, move, export, delete, new Separator(),
            ProjectMenuItem("刷新资源", RefreshProjectAsync), ProjectMenuItem("打开项目目录", ShowProjectDirectoryAsync),
            ProjectMenuItem("关闭项目", CloseProjectAsync) } };
        menu.Opening += (_, _) =>
        {
            bool active = Context.Resources is not null && !_wb.IsSimulating;
            bool valid = false, single = false;
            try { var nodes = OperationNodes(target); valid = nodes.Length != 0; single = nodes.Length == 1; }
            catch (InvalidOperationException) { }
            open.IsVisible = active && single && (target ?? SelectedNode) is { } node && CanOpenToolResource(node);
            create.IsVisible = file.IsVisible = import.IsVisible = importDirectory.IsVisible = append.IsVisible = active;
            rename.IsVisible = active && single;
            cut.IsVisible = copy.IsVisible = move.IsVisible = export.IsVisible = delete.IsVisible = active && valid;
            paste.IsVisible = active && _resourceClipboard.Count > 0;
        };
        return menu;
    }

    private async void ResourceKeyDown(object? sender, KeyEventArgs e)
    {
        if (_wb.IsSimulating || Context.Resources is null) return;
        Func<Task>? action = (e.Key, e.KeyModifiers) switch
        {
            (Key.F2, KeyModifiers.None) => () => RenameResourceAsync(null),
            (Key.Delete, KeyModifiers.None) => () => DeleteResourcesAsync(null),
            (Key.C, KeyModifiers.Control) => () => CopyResourcesAsync(null, false),
            (Key.X, KeyModifiers.Control) => () => CopyResourcesAsync(null, true),
            (Key.V, KeyModifiers.Control) => () => PasteResourcesAsync(null),
            _ => null
        };
        if (action is null) return;
        e.Handled = true; await RunAsync(action);
    }
}