using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorCanvas2D
{
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Handled || e.Delta.Y == 0 || _panPointer is not null) return;
        var p = e.GetPosition(this);
        _camera.ZoomAt(new(p.X, p.Y), Math.Pow(1.2, e.Delta.Y));
        Publish(); e.Handled = true;
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || _panPointer is not null) return;
        SetConnectionTip(null);
        var buttons = e.GetCurrentPoint(this).Properties;
        if (buttons.IsMiddleButtonPressed)
        {
            Focus(); _last = e.GetPosition(this); _panPointer = e.Pointer;
            e.Pointer.Capture(this); e.Handled = true; return;
        }
        if (!buttons.IsLeftButtonPressed || !OnCanvasBackground(e)) return;
        Focus(); ConnectionPressed?.Invoke(_links.HitTest(e.GetPosition(this)), false); e.Handled = true;
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_panPointer == e.Pointer)
        {
            var p = e.GetPosition(this);
            _camera.Pan(p.X - _last.X, p.Y - _last.Y);
            _last = p; Publish(); e.Handled = true; return;
        }
        string? tip = OnCanvasBackground(e) && ConnectionHint is not null && _links.HitTest(e.GetPosition(this)) >= 0
            ? ConnectionHint : null;
        SetConnectionTip(tip);
    }
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e); SetConnectionTip(null);
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_panPointer == e.Pointer && !e.GetCurrentPoint(this).Properties.IsMiddleButtonPressed)
        { _panPointer = null; e.Pointer.Capture(null); e.Handled = true; return; }
        if (e.Handled || e.InitialPressMouseButton != MouseButton.Right || !OnCanvasBackground(e)) return;
        int index = _links.HitTest(e.GetPosition(this));
        if (index >= 0 || BackgroundContextMenu) { Focus(); ConnectionPressed?.Invoke(index, true); e.Handled = true; }
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (ShortcutBlocked(e)) return;
        if (MatchesShortcut("view.fit", e)) { FitAll(); e.Handled = true; }
        else if (MatchesShortcut("edit.delete", e) && SelectedConnection >= 0)
        { ConnectionDeleteRequested?.Invoke(); e.Handled = true; }
    }
    private void SetConnectionTip(string? tip)
    {
        if (Equals(ToolTip.GetTip(this), tip)) return;
        ToolTip.SetIsOpen(this, false); ToolTip.SetTip(this, tip);
        if (tip is not null) ToolTip.SetIsOpen(this, true);
    }
    private bool OnCanvasBackground(PointerEventArgs e) => ReferenceEquals(e.Source, this) || ReferenceEquals(e.Source, _layer);
}