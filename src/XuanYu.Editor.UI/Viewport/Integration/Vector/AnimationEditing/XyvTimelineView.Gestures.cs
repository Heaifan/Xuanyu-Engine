using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using System.Globalization;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    private Rect SelectionBox => new(new Point(Math.Max(Names, Math.Min(_boxStart.X, _boxEnd.X)), Math.Max(HeaderBottom, Math.Min(_boxStart.Y, _boxEnd.Y))),
        new Point(Math.Max(Names, Math.Max(_boxStart.X, _boxEnd.X)), Math.Max(HeaderBottom, Math.Max(_boxStart.Y, _boxEnd.Y))));
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsRightButtonPressed) { RequestKeyMenu(e.GetPosition(this)); e.Handled = true; return; }
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Focus(); var p = e.GetPosition(this);
        if (!_namesOnly && p.X >= Names && p.Y >= HeaderBottom && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            _boxing = true; _boxStart = _boxEnd = p; e.Pointer.Capture(this); e.Handled = true;
            InvalidateVisual(); return;
        }
        int visible = (int)Math.Floor((p.Y - Header) / Lane);
        if (p.Y >= HeaderBottom && visible >= 0 && visible < _rows.Count)
        {
            var item = _rows[visible];
            if (p.X >= Names - EyeWidth - 4 && p.X < Names) { ToggleRowVisibility(item); e.Handled = true; return; }
            if (!item.IsGroup && p.X < Names) { SelectName(item.ChannelIndex, e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Shift)); e.Handled = true; return; }
            if (item.IsGroup && p.X < Names)
            {
                double chevronEnd = 8 + Math.Min(10, item.Depth) * 9 + 14;
                if (p.X <= chevronEnd) ToggleGroup(item);
                else SelectNames(item.Channels, e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Shift));
                e.Handled = true; return;
            }
            if (!item.IsGroup && TrackVisible(item.ChannelIndex) && PressChannel(e, p, item.ChannelIndex)) return;
        }
        if (_namesOnly || p.X < Names) return;
        _scrubbing = true; e.Pointer.Capture(this); BeginEdgeGesture(p.X, e.KeyModifiers); UpdateEdgeGesture(p.X, e.KeyModifiers); e.Handled = true;
    }
    private bool PressChannel(PointerPressedEventArgs e, Point p, int row)
    {
        _nameSelection.Clear(); _selected = row; var keys = _channels[row].KeySeconds; int near = -1;
        if (p.X >= Names && keys.Count > 0)
        {
            int k = Enumerable.Range(0, keys.Count).MinBy(i => Math.Abs(X(keys[i]) - p.X));
            if (Math.Abs(X(keys[k]) - p.X) <= KeyHitRadius && X(keys[k]) >= Names && X(keys[k]) <= Bounds.Width) near = k;
        }
        bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        if (near < 0) _keys.Clear();
        else if (shift) { if (!_keys.Add((row, near))) _keys.Remove((row, near)); }
        else if (!_keys.Contains((row, near))) { _keys.Clear(); _keys.Add((row, near)); }
        NotifySelection();
        if (near < 0) { if (p.X < Names) e.Handled = true; return false; }
        Seek?.Invoke(keys[near]);
        if (!shift) { _dragging = true; _dragStart = p.X; _dragAnchor = keys[near]; _dragDelta = 0; e.Pointer.Capture(this); BeginEdgeGesture(p.X, e.KeyModifiers); }
        e.Handled = true; return true;
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e); var p = e.GetPosition(this);
        if (_scrubbing || _dragging) UpdateEdgeGesture(p.X, e.KeyModifiers);
        if (_boxing) { _boxEnd = p; InvalidateVisual(); }
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); if (!_scrubbing && !_dragging && !_boxing) return;
        var p = e.GetPosition(this);
        if (_scrubbing || _dragging) UpdateEdgeGesture(p.X, e.KeyModifiers);
        double delta = _dragging && _edgeDragStarted ? _dragDelta : 0;
        if (_boxing) { _boxEnd = p; FinishBox(); }
        ResetGesture(); e.Pointer.Capture(null); e.Handled = true;
        if (delta != 0) KeysMoved?.Invoke(delta, _dragAnchor + delta);
    }
    private void FinishBox()
    {
        var rect = SelectionBox; _keys.Clear(); _nameSelection.Clear();
        for (int visible = 0; visible < _rows.Count; visible++)
        {
            int row = _rows[visible].ChannelIndex;
            if (row < 0 || !TrackVisible(row)) continue;
            for (int k = 0; k < _channels[row].KeySeconds.Count; k++)
            {
                double x = X(_channels[row].KeySeconds[k]);
                if (x >= Names && x <= Bounds.Width && rect.Contains(new Point(x, Y(visible)))) _keys.Add((row, k));
            }
        }
        if (_keys.Count > 0) _selected = _keys.Min(k => k.Row);
        NotifySelection();
    }
    private void DrawHeadTime(DrawingContext context, double head, double seconds)
    {
        string value = seconds.ToString("0.000", CultureInfo.InvariantCulture) + "s";
        var text = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Font, 11, EditorTheme.PanelBg);
        double x = Math.Clamp(head - text.Width / 2 - 4, Names, Math.Max(Names, Bounds.Width - text.Width - 8));
        context.DrawRectangle(HeadBrush, null, new Rect(x, _scrollY + 1, text.Width + 8, 16), 3, 3);
        context.DrawText(text, new Point(x + 4, _scrollY + 1));
    }
}