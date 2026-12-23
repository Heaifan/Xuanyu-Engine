using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Input;
using XuanYu.Editor.Camera;

namespace XuanYu.Editor.UI;

public sealed partial class ViewportSharedHost
{
    private void OnViewportKeyDown(object? sender, KeyEventArgs e)
    {
        if (ShortcutBlocked(e)) return;
        if (TryHandleG07TransformKey(e) || TryHandleBrushKey(e))
        {
            e.Handled = true;
            return;
        }
        if (MatchesShortcut("view.fit", e))
        {
            OnCameraShortcut(ViewportCameraShortcut.Home);
            e.Handled = true;
        }
        else if (MatchesShortcut("view.focus", e) && !_wb.IsSimulating)
        {
            OnCameraShortcut(ViewportCameraShortcut.FocusSelection);
            e.Handled = true;
        }
        else
        {
            if (e.KeyModifiers != KeyModifiers.None) return;
            GameCameraKey key = MapGameKey(e.Key);
            if (key == GameCameraKey.None) return;
            _wb.SetGameCameraKey(key, true);
            e.Handled = _wb.IsSimulating;
        }
    }

    private void OnViewportKeyUp(object? sender, KeyEventArgs e)
    {
        var key = MapGameKey(e.Key);
        if (key == GameCameraKey.None) return;
        _wb.SetGameCameraKey(key, false);
        e.Handled = _wb.IsSimulating;
    }

    internal static GameCameraKey MapGameKey(Key key) => key switch
    {
        Key.W => GameCameraKey.Forward,
        Key.S => GameCameraKey.Backward,
        Key.A => GameCameraKey.Left,
        Key.D => GameCameraKey.Right,
        _ => GameCameraKey.None
    };
}