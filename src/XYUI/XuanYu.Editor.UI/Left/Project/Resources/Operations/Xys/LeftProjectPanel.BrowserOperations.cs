using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal Action? XysFileOperationGuard { get; set; }

    internal void OpenBrowserCreationMenu(Control anchor, ProjectFileNode target)
    { if (CanManageFiles) ShowBlankResourceMenu(anchor, target, false); }

    internal void BindBrowserRow(Control row, ProjectFileNode target) => BindResourceHeader(row, target, true);

    internal void BindBrowserDragSurface(Control surface)
    {
        surface.AddHandler(InputElement.PointerMovedEvent, ResourcePointerMoved, RoutingStrategies.Bubble, true);
        surface.AddHandler(InputElement.PointerReleasedEvent, (_, _) =>
        { _dragPress = null; if (_dragToken is null) _dragNode = null; }, RoutingStrategies.Tunnel, true);
    }

    private void BindFolderExpansion(Control header, ProjectFileNode node)
    {
        header.Tapped += (_, e) => ExpandFolderHeader(node, e);
        header.DoubleTapped += (_, e) => { ExpandFolderHeader(node, e); e.Handled = true; };
    }

    internal async Task HandleBrowserResourceKey(ProjectFileNode? target, KeyEventArgs e)
    {
        if (ShortcutBlocked(e) || _wb.IsSimulating || Context.Resources is null) return;
        if (MatchesShortcut("resource.refresh", e)) { e.Handled = true; await RefreshProjectAsync(); return; }
        if (target is null) return;
        bool root = Path.GetRelativePath(RequireResources().Project.RootPath, target.Path) == ".";
        Func<Task>? action = null;
        if (MatchesShortcut("edit.rename", e) && !root) action = () => RenameResourceAsync(target);
        else if (MatchesShortcut("edit.delete", e) && !root) action = () => DeleteResourcesAsync(target);
        else if (MatchesShortcut("edit.copy", e) && !root) action = () => CopyResourcesAsync(target, false);
        else if (MatchesShortcut("edit.cut", e) && !root) action = () => CopyResourcesAsync(target, true);
        else if (MatchesShortcut("edit.paste", e)) action = () => PasteResourcesAsync(target);
        if (action is null) return;
        e.Handled = true; await RunAsync(action);
    }
}