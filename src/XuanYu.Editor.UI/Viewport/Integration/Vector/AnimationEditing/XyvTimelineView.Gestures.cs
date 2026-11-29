using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using System.Globalization;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    private Rect SelectionBox => new(new Point(Math.Min(_boxStart.X, _boxEnd.X), Math.Min(_boxStart.Y, _boxEnd.Y)),
        new Point(Math.Max(_boxStart.X, _boxEnd.X), Math.Max(_boxStart.Y, _boxEnd.Y)));
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Focus(); var p = e.GetPosition(this);
        if (p.X >= Names && p.Y >= Header && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            _boxing = true; _boxStart = _boxEnd = p; e.Pointer.Capture(this); e.Handled = true;
            InvalidateVisual(); return;
        }
        int row = (int)Math.Floor((p.Y - Header) / Lane);
        if (row >= 0 && row < _channels.Count)
        {
            _selected = row; var keys = _channels[row].KeySeconds; int near = -1;
            if (p.X >= Names && keys.Count > 0)
            { int k = Enumerable.Range(0, keys.Count).MinBy(i => Math.Abs(X(keys[i]) - p.X)); if (Math.Abs(X(keys[k]) - p.X) <= 7) near = k; }
            bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            if (near < 0) _keys.Clear();
            else if (shift) { if (!_keys.Add((row, near))) _keys.Remove((row, near)); }
            else if (!_keys.Contains((row, near))) { _keys.Clear(); _keys.Add((row, near)); }
            NotifySelection();
            if (near >= 0)
            {
                Seek?.Invoke(keys[near]);
                if (!shift) { _dragging = true; _dragStart = p.X; _dragAnchor = keys[near]; _dragDelta = 0; e.Pointer.Capture(this); }
                e.Handled = true; return;
            }
        }
        if (p.X < Names) return;
        _scrubbing = true; e.Pointer.Capture(this); Seek?.Invoke(Time(p.X)); e.Handled = true;
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e); var p = e.GetPosition(this);
        if (_scrubbing) Seek?.Invoke(Time(p.X));
        if (_dragging) { _dragDelta = (p.X - _dragStart) / Span * _duration; InvalidateVisual(); }
        if (_boxing) { _boxEnd = p; InvalidateVisual(); }
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); if (!_scrubbing && !_dragging && !_boxing) return;
        var p = e.GetPosition(this);
        double delta = _dragging && Math.Abs(p.X - _dragStart) >= 3 ? (p.X - _dragStart) / Span * _duration : 0;
        if (_boxing) { _boxEnd = p; FinishBox(); }
        ResetGesture(); e.Pointer.Capture(null); e.Handled = true;
        if (delta != 0) KeysMoved?.Invoke(delta, _dragAnchor + delta);
    }
    private void FinishBox()
    {
        var rect = SelectionBox; _keys.Clear();
        for (int row = 0; row < _channels.Count; row++)
            for (int key = 0; key < _channels[row].KeySeconds.Count; key++)
                if (rect.Contains(new Point(X(_channels[row].KeySeconds[key]), Y(row)))) _keys.Add((row, key));
        if (_keys.Count > 0) _selected = _keys.Min(k => k.Row);
        NotifySelection();
    }
    private void DrawDragTime(DrawingContext context, double head)
    {
        string value = $"{_dragAnchor + _dragDelta:0.000}s";
        var text = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Font, 11, Brushes.White);
        double x = Math.Clamp(head - text.Width / 2 - 4, Names, Math.Max(Names, Bounds.Width - text.Width - 8));
        context.FillRectangle(Orange, new Rect(x, 1, text.Width + 8, 16));
        context.DrawText(text, new Point(x + 4, 1));
    }
}