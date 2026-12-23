using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Input;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Preview;
using XuanYu.World.Maps;

namespace XuanYu.Editor.UI;

public sealed partial class ViewportSharedHost
{
    internal event Action? G07TransformCommitted;

    private bool TryHandleG07TransformKey(KeyEventArgs e)
    {
        if (HandleModalKey(e)) return true;
        if (_gizmoDrag is not null)
        {
            if (e.Key == Key.Escape) FinishG07Drag(false);
            else if (e.Key == Key.Enter) FinishG07Drag(true);
            return true;
        }
        if (TryWorldToolShortcut(e)) return true;
        if (!CanUseEntityGizmo ||
            !(e.KeyModifiers == KeyModifiers.None && e.Key is (Key.G or Key.S or Key.B) ||
              e.KeyModifiers == KeyModifiers.Shift && e.Key == Key.R)) return false;
        var item = _wb.Scene.Selected!;
        if (e.Key == Key.B && !item.IsGeographic) return false;
        if (e.Key == Key.B) GroundSelectedG07Entity(item.Id);
        else BeginModalTransform(e.Key switch
        {
            Key.R => GeoGizmoMode.Rotate, Key.S => GeoGizmoMode.Scale, _ => GeoGizmoMode.Translate
        });
        return true;
    }

    private bool TryWorldToolShortcut(KeyEventArgs e)
    {
        if (_wb.IsSimulating || _wb.CurrentId != PageId.World) return false;
        if (MatchesShortcut("view.select", e)) _wb.SetG07TranslateMode(false);
        else if (MatchesShortcut("view.move", e)) _wb.SetG07TranslateMode(true);
        else if (MatchesShortcut("view.rotate", e)) _wb.SetG07GizmoMode(GeoGizmoMode.Rotate);
        else if (MatchesShortcut("view.scale", e)) _wb.SetG07GizmoMode(GeoGizmoMode.Scale);
        else return false;
        return true;
    }

    private void GroundSelectedG07Entity(Guid id)
    {
        var status = _wb.GroundG07Entity(_g07Cpu!, id);
        if (status == GeoSampleStatus.Valid)
        {
            _wb.Log.Write("[E6/全球实体] B · 底部贴地已应用");
            G07TransformCommitted?.Invoke();
        }
        else _wb.Log.Warn($"[E6/全球实体] 贴地失败：{status}，位置未修改。");
    }
}