using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private bool CanCreateInWorld => _worldTree && _wb.CurrentId == PageId.World &&
        !_wb.IsSimulating && Context.Resources is not null && _wb.ActiveScenePath is not null;

    private static bool IsBlankResourceSource(Control anchor, object? source)
    {
        if (source is not Control control) return false;
        return !new[] { control }.Concat(control.GetVisualAncestors().OfType<Control>())
            .TakeWhile(c => !ReferenceEquals(c, anchor))
            .Any(c => c is TreeViewItem or ScrollBar or Thumb or Button or TextBox or ComboBox or CheckBox);
    }

    internal void OpenBlankWorldCreateMenu(object? sender, PointerPressedEventArgs e)
    {
        if (e.Handled || !CanCreateInWorld || sender is not Control anchor ||
            !e.GetCurrentPoint(anchor).Properties.IsLeftButtonPressed || e.KeyModifiers != KeyModifiers.None ||
            !IsBlankResourceSource(anchor, e.Source)) return;
        e.Handled = true;
        _sceneCommands.CreateBlankSceneMenu().Open(anchor);
    }

    internal void OpenBlankResourceMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (e.Handled || sender is not Control anchor || !e.TryGetPosition(anchor, out _) ||
            !IsBlankResourceSource(anchor, e.Source)) return;
        // 空白区不得继承当前选中资源的删除等命令。
        e.Handled = true;
        if (Context.Resources is null || _wb.IsSimulating || Snapshot is not { } root) return;
        var target = SelectedNode is { IsDirectory: true } selected ? selected :
            _scope == ProjectResourceScope.All ? root : root.Children.FirstOrDefault(n =>
                n.IsDirectory && n.Name.Equals(_scope.ToString(), StringComparison.OrdinalIgnoreCase)) ?? root;
        ShowBlankResourceMenu(anchor, target, CanCreateInWorld);
    }

    internal void OpenBrowserBlankMenu(Control anchor, ContextRequestedEventArgs e, ProjectFileNode target)
    {
        if (e.Handled || !e.TryGetPosition(anchor, out _) ||
            !IsBlankResourceSource(anchor, e.Source)) return;
        e.Handled = true;
        if (Context.Resources is null || _wb.IsSimulating) return;
        ShowBlankResourceMenu(anchor, target, false);
    }

    private void ShowBlankResourceMenu(Control anchor, ProjectFileNode target, bool includeWorld)
    {
        var menu = includeWorld ? _sceneCommands.CreateBlankSceneMenu() : new ContextMenu();
        if (includeWorld) menu.Items.Add(new Separator());
        MenuItem Item(string title, Func<Task> action) => ProjectMenuItem(title, () => RunAsync(action));
        menu.Items.Add(Item("新建文件夹", () => CreateFolderAsync(target)));
        menu.Items.Add(Item("新建文件", () => NewResourceAsync(target)));
        if (CanCreateXys(target)) menu.Items.Add(XysCreationMenu(target));
        if (CanCreateXyl(target)) menu.Items.Add(XylCreationMenu(() => target));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("导入文件", () => ImportResourcesAsync(target)));
        menu.Items.Add(Item("导入文件夹", () => ImportDirectoryAsync(target)));
        if (_resourceClipboard.Count > 0 && (!_cutResources || CanManageFiles))
            menu.Items.Add(Item(ShortcutHint("粘贴", "edit.paste"), () => PasteResourcesAsync(target)));
        menu.Items.Add(new Separator());
        menu.Items.Add(ProjectMenuItem("刷新资源", RefreshProjectAsync));
        menu.Items.Add(ProjectMenuItem("打开项目目录", ShowProjectDirectoryAsync));
        menu.Open(anchor);
    }
}