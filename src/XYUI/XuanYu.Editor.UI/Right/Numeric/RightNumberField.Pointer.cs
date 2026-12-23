using Avalonia.Input;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightNumberField
{
    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(_surface).Properties.IsLeftButtonPressed)
            return;
        _pressed = true;
        _dragged = false;
        _startX = e.GetPosition(_surface).X;
        _startValue = _editing && TransformNumber.TryParse(_edit.Text, out float typed) ? typed : _value;
        e.Pointer.Capture(_surface);
        e.Handled = true;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_pressed) return;
        float pixels = (float)(e.GetPosition(_surface).X - _startX);
        if (!_dragged && MathF.Abs(pixels) < 4f) return;
        if (!_dragged)
        {
            _dragged = true;
            _scrub?.Invoke(true);
        }
        float multiplier = (e.KeyModifiers & KeyModifiers.Shift) != 0 ? .1f :
            (e.KeyModifiers & KeyModifiers.Control) != 0 ? 10f : 1f;
        Apply(TransformNumber.Scrub(_startValue, _step * multiplier, pixels));
        e.Handled = true;
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_pressed) return;
        bool wasDrag = _dragged;
        FinishPointerScrub();
        if (e.Pointer.Captured == _surface) e.Pointer.Capture(null);
        if (!wasDrag && !_editing) BeginEdit();
        else if (!wasDrag) _edit.SelectAll();
        e.Handled = true;
    }

    private void FinishPointerScrub()
    {
        if (!_pressed) return;
        _pressed = false;
        if (_dragged) _scrub?.Invoke(false);
        _dragged = false;
    }
}