using Avalonia.Threading;
using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    private readonly DispatcherTimer _edgeTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private double _edgePointerX, _dragStartTime;
    private bool _edgeDragStarted, _shiftTime;
    private (double First, double Last) _dragRange;
    public bool SnapSeconds { get; set; }
    public Func<IReadOnlyDictionary<int, int[]>, (double First, double Last)>? MoveRange { get; set; }
    private double ViewTime(double x) => _viewStart + Math.Clamp((x - Names - Pad) / Span, 0, 1) * _viewDuration;
    private void BeginEdgeGesture(double x, KeyModifiers modifiers)
    {
        _edgePointerX = x; _dragStartTime = ViewTime(x); _edgeDragStarted = false;
        _shiftTime = modifiers.HasFlag(KeyModifiers.Shift);
        _dragRange = _dragging ? MoveRange?.Invoke(Selection) ?? (double.NegativeInfinity, double.PositiveInfinity) : (0, 0);
        _edgeTimer.Start();
    }
    private void UpdateEdgeGesture(double x, KeyModifiers modifiers)
    { _shiftTime = modifiers.HasFlag(KeyModifiers.Shift); UpdateEdgeGesture(x); }
    private void UpdateEdgeGesture(double x)
    {
        _edgePointerX = x;
        if (_scrubbing) Seek?.Invoke(Math.Clamp(SnapTime(ViewTime(x), SnapSeconds || _shiftTime), 0, _duration));
        if (_dragging)
        {
            _edgeDragStarted |= Math.Abs(x - _dragStart) >= 3;
            if (_edgeDragStarted) { _dragDelta = Math.Clamp(SnapTime(_dragAnchor + ViewTime(x) - _dragStartTime, SnapSeconds || _shiftTime, true) - _dragAnchor, _dragRange.First, _dragRange.Last); InvalidateVisual(); }
        }
    }
    private void AdvanceEdgeGesture()
    {
        if (!_scrubbing && (!_dragging || !_edgeDragStarted)) return;
        double fraction = (_edgePointerX - Names - Pad) / Span;
        double next = XyvAnimationEdgeScroll.Advance(_viewStart, _viewDuration, _duration, fraction, .033);
        if (next == _viewStart) return;
        SetTimeWindow(next, _viewDuration); UpdateEdgeGesture(_edgePointerX);
    }
}