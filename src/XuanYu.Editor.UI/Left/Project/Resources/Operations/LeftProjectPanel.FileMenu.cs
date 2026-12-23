using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Xya;
namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal ContextMenu BuildResourceMenu(ProjectFileNode? target = null, Action<string>? browserOpen = null, bool library = false)
    {
        MenuItem Item(string title, Func<Task> action) => ProjectMenuItem(title, () => RunAsync(action));
        var open = ProjectMenuItem("在专业工具中打开", () =>
        {
            if ((target ?? SelectedNode) is { } node) { if (browserOpen is not null) browserOpen(node.Path); else OpenCurrentToolNode(node.Path); }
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
        var binding = Item("系统绑定…", () => EditFolderBindingAsync((target ?? SelectedNode)!));
        var rename = Item(browserOpen is null ? ShortcutHint("重命名", "edit.rename") : library ? "重命名文件" : ShortcutHint("重命名文件或目录", "edit.rename"), () => RenameResourceAsync(target));
        var cut = Item(ShortcutHint("剪切", "edit.cut"), () => CopyResourcesAsync(target, true));
        var copy = Item(ShortcutHint("复制", "edit.copy"), () => CopyResourcesAsync(target, false));
        var paste = Item(ShortcutHint("粘贴", "edit.paste"), () => PasteResourcesAsync(target));
        var move = Item("移动到…", () => MoveResourcesAsync(target));
        var export = Item("导出原文件", () => ExportResourcesAsync(target));
        var exportExperiment = Item("导出实验工程 JSON / ZIP", () => ExportExperimentResourceAsync(target));
        var delete = Item(ShortcutHint("永久删除资源", "edit.delete"), () => DeleteResourcesAsync(target));
        var locate = Item("在资源管理器中定位", () =>
        { if ((target ?? SelectedNode) is { } node) LocateInManager(node.Path); return Task.CompletedTask; });
        var append = Item("追加初始化资源…", AppendStarterAsync);
        ProjectFileNode? creationTarget = null;
        var property = Item("新建属性", () => CreateXysAsync(creationTarget, "property", "新建属性"));
        var component = Item("新建组件", () => CreateXysAsync(creationTarget, "component", "新建组件"));
        var template = Item("新建实体模板", () => CreateXysAsync(creationTarget, "template", "新建实体模板"));
        var xylCreation = XylCreationMenu(() => creationTarget);
        var creation = ResourceMenuGroup("新建与导入", create, file, property, component, template, xylCreation, import, importDirectory, append);
        var operations = ResourceMenuGroup("更多资源操作", move, export, exportExperiment, locate);
        var project = ResourceMenuGroup("项目操作", ProjectMenuItem("刷新资源", RefreshProjectAsync),
            ProjectMenuItem("打开项目目录", ShowProjectDirectoryAsync), ProjectMenuItem("关闭项目", CloseProjectAsync));
        var menu = new ContextMenu { Placement = Avalonia.Controls.PlacementMode.RightEdgeAlignedTop };
        foreach (var entry in new object[] { open, mechanism, openScene, saveScene, creation,
            binding, rename, cut, copy, paste, operations, delete, project }) menu.Items.Add(entry);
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
            openScene.IsVisible = active && _wb.CurrentId == PageId.World && single && selected?.Kind == ProjectResourceKind.Scene;
            saveScene.IsVisible = active && _worldTree && single && selected is not null && IsActiveSceneNode(selected);
            create.IsVisible = file.IsVisible = import.IsVisible = importDirectory.IsVisible = append.IsVisible = active && !mixed;
            binding.IsVisible = manage && single && selected is { IsDirectory: true } &&
                Path.GetRelativePath(RequireResources().Project.RootPath, selected.Path) != ".";
            rename.IsVisible = manage && single;
            cut.IsVisible = move.IsVisible = delete.IsVisible = manage && valid;
            copy.IsVisible = export.IsVisible = active && valid;
            exportExperiment.IsVisible = manage && single && selected?.Kind == ProjectResourceKind.XylExperiment;
            paste.IsVisible = active && !mixed && _resourceClipboard.Count > 0 && (!_cutResources || manage);
            locate.IsVisible = active && _wb.CurrentId != PageId.Project && single;
            creationTarget = selected;
            property.IsVisible = component.IsVisible = template.IsVisible = active && !mixed && single && CanCreateXys(selected);
            xylCreation.IsVisible = manage && !mixed && single && CanCreateXyl(selected);
            if (active && selected is { IsDirectory: true } && Path.GetRelativePath(RequireResources().Project.RootPath, selected.Path) != ".")
                _wb.Log.Write($"[XYS/创建菜单] 目标={selected.Path} 绑定={RequireResources().ResolveFolderBinding(selected.Path)} 权限={manage} 单选={single} 混选={mixed} 可见={property.IsVisible}");
            creation.IsVisible = creation.Items.OfType<MenuItem>().Any(i => i.IsVisible);
            operations.IsVisible = operations.Items.OfType<MenuItem>().Any(i => i.IsVisible);
            project.IsVisible = active;
            if (createEntity is not null) createEntity.IsVisible = active;
        };
        return menu;
    }

    private static MenuItem ResourceMenuGroup(string title, params MenuItem[] items)
    {
        var group = new MenuItem { Header = title };
        foreach (var item in items) group.Items.Add(item);
        return group;
    }
}
