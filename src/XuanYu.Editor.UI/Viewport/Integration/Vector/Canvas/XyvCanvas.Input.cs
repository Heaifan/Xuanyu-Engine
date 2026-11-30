using Avalonia;
using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        var p = e.GetPosition(this);
        if (!Plot.Contains(p) || e.Delta.Y == 0 || _gestureSource is not null || _boxPointer is not null || _pathPointer is not null || _penPoints.Count>0) return;
        Focus();
        _camera.ZoomAt(new(p.X - Ruler, p.Y - 24), Math.Pow(1.2, e.Delta.Y));
        Publish(); e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var p = e.GetPosition(this);
        if (!Plot.Contains(p)) return;
        Focus();
        _mouse = p; _hasMouse = true;
        var buttons = e.GetCurrentPoint(this).Properties;
        if (_modal)
        {
            if (buttons.IsLeftButtonPressed) FinishGesture(p, e.KeyModifiers);
            else if (buttons.IsRightButtonPressed) CancelGesture();
            e.Handled = true; return;
        }
        if (_gestureSource is not null || _panPointer is not null || _pathPointer is not null || _boxPointer is not null) return;
        if (_editingEnabled && _tool == XyvTool.Pen && buttons.IsRightButtonPressed)
        { CancelGesture(); e.Handled=true; return; }
        if (_editingEnabled && buttons.IsRightButtonPressed)
        {
            try { e.Handled=OpenObjectMenu(p); }
            catch(Exception error) { EditError?.Invoke(error.Message); e.Handled=true; }
            return;
        }
        if (buttons.IsMiddleButtonPressed && _penPoints.Count==0)
        {
            _last = p; _panPointer = e.Pointer; e.Pointer.Capture(this); e.Handled = true;
        }
        else if (buttons.IsLeftButtonPressed)
        {
            if (BeginBoxSelection(p, e)) { e.Handled = true; return; }
            if (!_editingEnabled) return;
            if (SpecialPress(p,e)) { e.Handled=true; return; }
            var handle = _tool == XyvTool.Select ? HitHandle(p) : XyvHandle.None;
            var tool = handle == XyvHandle.Rotate ? XyvTool.Rotate : handle != XyvHandle.None ? XyvTool.Scale : _tool;
            StartGesture(tool, p, e.Pointer, handle: handle);
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var p = e.GetPosition(this);
        _mouse = p; _hasMouse = true;
        if (MoveBoxSelection(p, e.Pointer)) { e.Handled = true; return; }
        if (SpecialMove(p,e.Pointer)) { e.Handled=true; return; }
        if (_modal || _editPointer == e.Pointer) { UpdateGesture(p, e.KeyModifiers); e.Handled = true; return; }
        if (_panPointer != e.Pointer) return;
        _camera.Pan(p.X - _last.X, p.Y - _last.Y);
        _last = p; Publish(); e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && FinishBoxSelection(e.GetPosition(this), e.Pointer)) { e.Handled = true; return; }
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && SpecialRelease(e.GetPosition(this),e.Pointer)) { e.Handled=true; return; }
        if (_editPointer == e.Pointer && !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        { FinishGesture(e.GetPosition(this), e.KeyModifiers); e.Handled = true; return; }
        if (_panPointer != e.Pointer || e.GetCurrentPoint(this).Properties.IsMiddleButtonPressed) return;
        _panPointer = null; e.Pointer.Capture(null); e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyModifiers != KeyModifiers.None) return;
        if (_boxPointer is not null) { if (e.Key == Key.Escape) CancelBoxSelection(); e.Handled = true; return; }
        if (SpecialKey(e.Key)) { e.Handled=true; return; }
        if (e.Key == Key.Escape) { CancelGesture(); SetTool(XyvTool.Select); e.Handled = true; return; }
        if (_gestureSource is not null || _panPointer is not null) return;
        if (_editingEnabled && _selected>=0 && _tool!=XyvTool.Nodes && e.Key==Key.Delete)
        { DeleteObjectRequested?.Invoke(); e.Handled=true; return; }
        if (e.Key == Key.Home) { FitAll(); e.Handled = true; return; }
        if (e.Key == Key.F && _interactionDocument is { } doc && _selected >= 0 &&
            _selected < doc.Layers.Count && doc.LayerBounds(_selected) is { } b)
        { _camera.Fit(b.Left, b.Top, Math.Max(b.Right - b.Left, 1), Math.Max(b.Bottom - b.Top, 1)); Publish(); e.Handled = true; return; }
        if (!_editingEnabled || !_hasMouse || !Plot.Contains(_mouse) || _selected < 0) return;
        XyvTool? tool = e.Key switch { Key.G => XyvTool.Move, Key.R => XyvTool.Rotate, Key.S => XyvTool.Scale, _ => null };
        if (tool is { } value) { StartGesture(value, _mouse, null, true); e.Handled = true; }
    }
}