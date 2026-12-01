using Avalonia;
using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    internal void BeginDuplicateMove()
    {
        if (_interactionDocument?.SelectionFrame(_selected) is not { } frame) return;
        var point = _hasMouse && Plot.Contains(_mouse) ? _mouse : Project(frame.Center.X,frame.Center.Y);
        Focus(); StartGesture(XyvTool.Move,point,null,true);
    }
    internal bool TryZoomShortcut(KeyEventArgs e)
    {
        if (_gestureSource is not null || _pathPointer is not null || _boxPointer is not null || _panPointer is not null || _penPoints.Count>0) return false;
        if (e.KeyModifiers == KeyModifiers.Control && e.Key == Key.D0) { ResetZoom(); return true; }
        if (e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return false;
        double factor = e.Key switch { Key.Add or Key.OemPlus => 1.2, Key.Subtract or Key.OemMinus => 1/1.2, _ => 0 };
        if (factor == 0) return false;
        var p = _hasMouse && Plot.Contains(_mouse) ? _mouse : Plot.Center;
        _camera.ZoomAt(new(p.X-Ruler,p.Y-24),factor); Publish(); return true;
    }
    internal bool TryTransformShortcut(KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || !_editingEnabled || _selected < 0 || _gestureSource is not null ||
            _pathPointer is not null || _boxPointer is not null || _panPointer is not null || _penPoints.Count>0 || _tool == XyvTool.Nodes) return false;
        XyvTool? tool = e.Key switch { Key.G => XyvTool.Move, Key.R => XyvTool.Rotate, Key.S => XyvTool.Scale, _ => null };
        if (tool is not { } value || _interactionDocument is not { } doc ||
            CurrentGestureFrame(doc,_objectSelection,_selected) is not { } frame) return false;
        var anchor=frame.Project(new(frame.Bounds.Right,frame.Bounds.Bottom));
        var point=_hasMouse && Plot.Contains(_mouse) ? _mouse : Project(anchor.X,anchor.Y);
        var center = Project(frame.Center.X, frame.Center.Y);
        double dx = point.X - center.X, dy = point.Y - center.Y;
        if (value != XyvTool.Move && dx * dx + dy * dy < 4)
            point=new(point.X+40,point.Y);
        Focus(); return StartGesture(value,point,null,true);
    }
}

internal sealed partial class XyvPanel
{
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !ReferenceEquals(Child,_vectorWorkspace)) return;
        if (Avalonia.Controls.TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Avalonia.Controls.TextBox) return;
        if (_layers.IsKeyboardFocusWithin || (!_animationMode && _canvas.IsKeyboardFocusWithin))
        { if (TryLayerClipboard(e)) { e.Handled=true; return; } }
        if (!_animationMode && _layers.IsKeyboardFocusWithin)
            e.Handled = _canvas.TryZoomShortcut(e) || _canvas.TryTransformShortcut(e);
    }
}