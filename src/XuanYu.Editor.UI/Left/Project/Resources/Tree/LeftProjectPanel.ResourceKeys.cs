using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Preview;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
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
