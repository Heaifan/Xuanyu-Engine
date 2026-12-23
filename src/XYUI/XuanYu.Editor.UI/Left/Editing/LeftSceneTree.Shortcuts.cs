using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftSceneTree
{
    private void OnTreeKeyDown(object? sender, KeyEventArgs e)
    {
        if (ShortcutBlocked(e))
            return;

        if (e.Key == Key.A && e.KeyModifiers == KeyModifiers.Shift)
        {
            Control target = this;
            if (_scene.SelectedId is { } id &&
                _objectRows.TryGetValue(id, out LeftTreeRow? row))
                target = row;
            target.ContextMenu?.Open(target);
            e.Handled = true;
            return;
        }

        if (_scene.SelectedId is not { } selected ||
            !_objectRows.TryGetValue(selected, out LeftTreeRow? item))
            return;

        if (MatchesShortcut("edit.rename", e))
        {
            item.BeginRename(name => _scene.Rename(selected, name));
            e.Handled = true;
        }
        else if (MatchesShortcut("edit.duplicate", e))
        {
            _scene.CopyEntity(selected);
            e.Handled = true;
        }
        else if (MatchesShortcut("edit.delete", e))
        {
            _scene.Delete(selected);
            e.Handled = true;
        }
    }
}