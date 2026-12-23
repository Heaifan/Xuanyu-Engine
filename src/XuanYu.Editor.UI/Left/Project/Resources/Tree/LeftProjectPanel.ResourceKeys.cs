using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Preview;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private async void ResourceKeyDown(object? sender, KeyEventArgs e)
    {
        if (ShortcutBlocked(e) || _wb.IsSimulating || Context.Resources is null) return;
        if (MatchesShortcut("resource.refresh", e)) { e.Handled = true; await RefreshProjectAsync(); return; }
        if (_worldTree && SelectedWorldEntity is not null) { HandleWorldEntityKey(e); return; }
        if (_worldTree && _projectTree.SelectedItems?.OfType<TreeViewItem>().Any(i => i.Tag is PreviewObject) == true) return;
        if (_worldTree && e.Key == Key.A && e.KeyModifiers == KeyModifiers.Shift && SelectedNode is { } node && IsActiveSceneNode(node))
        { var menu = _sceneCommands.CreateSceneMenu(); menu.Open(_projectTree); e.Handled = true; return; }
        Func<Task>? action = null;
        if (MatchesShortcut("edit.rename", e)) action = () => RenameResourceAsync(null);
        else if (MatchesShortcut("edit.delete", e)) action = () => DeleteResourcesAsync(null);
        else if (MatchesShortcut("edit.copy", e)) action = () => CopyResourcesAsync(null, false);
        else if (MatchesShortcut("edit.cut", e)) action = () => CopyResourcesAsync(null, true);
        else if (MatchesShortcut("edit.paste", e)) action = () => PasteResourcesAsync(null);
        if (action is null) return;
        e.Handled = true; await RunAsync(action);
    }
}