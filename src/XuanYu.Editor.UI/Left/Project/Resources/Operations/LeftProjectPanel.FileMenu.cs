using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal ContextMenu BuildResourceMenu(ProjectFileNode? target = null)
    {
        MenuItem Item(string title, Func<Task> action) => ProjectMenuItem(title, () => RunAsync(action));
        var open = ProjectMenuItem("在专业工具中打开", () =>
        {
            if ((target ?? SelectedNode) is { } node) OpenCurrentToolNode(node.Path);
            return Task.CompletedTask;
        });
        var mechanism = Item("启用机制", () =>
        {
            var node = (target ?? SelectedNode)!;
            _wb.SetMechanismEnabled(node.Path, !_wb.IsMechanismEnabled(node.Path));
            ShowProjectTree(RequireResources().Project, true); RevealOperationResult(node.Path);
            return Task.CompletedTask;
        });
        var openScene = Item("加载场景", () => OpenSceneResourceAsync((target ?? SelectedNode)!));
        var saveScene = Item("保存当前场景", () => { _wb.SaveProjectScene(); return Task.CompletedTask; });
        var create = Item("新建文件夹", () => CreateFolderAsync(target));
        var file = Item("新建文件", () => NewResourceAsync(target));
        var import = Item("导入文件", () => ImportResourcesAsync(target));
        var importDirectory = Item("导入文件夹", () => ImportDirectoryAsync(target));
        var rename = Item("重命名文件    F2", () => RenameResourceAsync(target));
        var cut = Item("剪切    Ctrl+X", () => CopyResourcesAsync(target, true));
        var copy = Item("复制    Ctrl+C", () => CopyResourcesAsync(target, false));
        var paste = Item("粘贴    Ctrl+V", () => PasteResourcesAsync(target));
        var move = Item("移动到…", () => MoveResourcesAsync(target));
        var export = Item("导出原文件", () => ExportResourcesAsync(target));
        var exportExperiment = Item("导出实验工程 JSON / ZIP", () => ExportExperimentResourceAsync(target));
        var delete = Item("永久删除资源    Del", () => DeleteResourcesAsync(target));
        var locate = Item("在资源管理器中定位", () =>
        { if ((target ?? SelectedNode) is { } node) LocateInManager(node.Path); return Task.CompletedTask; });
        var append = Item("追加初始化资源…", AppendStarterAsync);
        var menu = new ContextMenu();
        foreach (var entry in new object[] { open, mechanism, openScene, saveScene, create, file, import, importDirectory, append, new Separator(),
            rename, cut, copy, paste, move, export, exportExperiment, delete, locate, new Separator(),
            ProjectMenuItem("刷新资源", RefreshProjectAsync), ProjectMenuItem("打开项目目录", ShowProjectDirectoryAsync),
            ProjectMenuItem("关闭项目", CloseProjectAsync) }) menu.Items.Add(entry);
        MenuItem? createEntity = target is not null && IsActiveSceneNode(target) ? _sceneCommands.CreateUnifiedCreateItem() : null;
        if (createEntity is not null) menu.Items.Insert(0, createEntity);
        menu.Opening += (_, _) =>
        {
            bool active = Context.Resources is not null && !_wb.IsSimulating;
            bool valid = false, single = false;
            bool mixed = target is null && _projectTree.SelectedItems?.OfType<TreeViewItem>().Any(i => i.Tag is PreviewObject) == true;
            try { var nodes = OperationNodes(target); valid = nodes.Length != 0; single = nodes.Length == 1; }
            catch (InvalidOperationException) { }
            if (mixed) valid = single = false;
            var selected = target ?? SelectedNode;
            bool manage = active && CanManageFiles;
            open.IsVisible = single && selected is { } node && CanOpenToolResource(node);
            mechanism.IsVisible = manage && single && selected?.Kind == ProjectResourceKind.XyrWorkflow;
            if (mechanism.IsVisible) mechanism.Header = _wb.IsMechanismEnabled(selected!.Path) ? "停用机制" : "启用机制";
            openScene.IsVisible = active && _worldTree && single && selected?.Kind == ProjectResourceKind.Scene;
            saveScene.IsVisible = active && _worldTree && single && selected is not null && IsActiveSceneNode(selected);
            create.IsVisible = file.IsVisible = import.IsVisible = importDirectory.IsVisible = append.IsVisible = active && !mixed;
            rename.IsVisible = manage && single;
            cut.IsVisible = move.IsVisible = delete.IsVisible = manage && valid;
            copy.IsVisible = export.IsVisible = active && valid;
            exportExperiment.IsVisible = manage && single && selected?.Kind == ProjectResourceKind.XylExperiment;
            paste.IsVisible = active && !mixed && _resourceClipboard.Count > 0 && (!_cutResources || manage);
            locate.IsVisible = active && _wb.CurrentId != PageId.Project && single;
        };
        return menu;
    }

    private async void ResourceKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || _wb.IsSimulating || Context.Resources is null || e.Source is TextBox) return;
        if (_worldTree && SelectedWorldEntity is not null) { HandleWorldEntityKey(e); return; }
        if (_worldTree && _projectTree.SelectedItems?.OfType<TreeViewItem>().Any(i => i.Tag is PreviewObject) == true) return;
        if (_worldTree && e.Key == Key.A && e.KeyModifiers == KeyModifiers.Shift && SelectedNode is { } node && IsActiveSceneNode(node))
        { var menu = _sceneCommands.CreateSceneMenu(); menu.Open(_projectTree); e.Handled = true; return; }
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