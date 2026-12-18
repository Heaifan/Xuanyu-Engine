using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using System.Globalization;
using XuanYu.Editor.Timeline;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    private double _viewStart, _viewDuration = 1;
    private bool _middlePan;
    private double _middleX;
    public event Action? TimeWindowChanged;
    public (double Start, double Span, double Extent) TimeWindow => (_viewStart, _viewDuration, _duration);
    public void ScrollTime(double fraction) => SetTimeWindow((_duration - _viewDuration) * fraction, _viewDuration);
    public void RevealTime(double seconds)
    { if (seconds < _viewStart || seconds > _viewStart + _viewDuration) SetTimeWindow(seconds - _viewDuration / 2, _viewDuration); }
    public void FollowPlayback(double seconds)
    {
        double start = EditorTimelineFollow.CenteredStart(seconds, _viewDuration, _duration - _viewDuration);
        if (start != _viewStart) SetTimeWindow(start, _viewDuration);
    }
    public void FitTime() => SetTimeWindow(0, _duration);
    public void ZoomTime(double factor) => ZoomAt(factor, Time(Names + Pad + Span / 2), .5);
    private void SetTimeWindow(double start, double duration)
    {
        _viewDuration = Math.Clamp(duration, _duration / 256, _duration);
        _viewStart = Math.Clamp(start, 0, _duration - _viewDuration);
        InvalidateVisual(); TimeWindowChanged?.Invoke();
    }
    private void ZoomAt(double factor, double anchor, double fraction)
    {
        double next = Math.Clamp(_viewDuration * factor, _duration / 256, _duration);
        SetTimeWindow(anchor - next * fraction, next);
    }
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        double x = e.GetPosition(this).X;
        if (_namesOnly || x < Names || _dragging || _boxing || _scrubbing || _middlePan) return;
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            double fraction = Math.Clamp((x - Names - Pad) / Span, 0, 1);
            ZoomAt(Math.Pow(.8, e.Delta.Y), _viewStart + fraction * _viewDuration, fraction);
        }
        else if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            SetTimeWindow(_viewStart - e.Delta.Y * _viewDuration * .15, _viewDuration);
        e.Handled = true;
    }
    private IEnumerable<double> RulerTimes() => XyvTimeInput.Ticks(_viewStart, _viewDuration, Span);
    private double SnapTime(double seconds, bool enabled, bool moving = false) => XyvTimeInput.Snap(seconds, enabled,
        _viewDuration / Span, RulerTimes(), _channels.SelectMany((c, row) =>
            TrackVisible(row) ? c.KeySeconds.Where((t, key) => t >= _viewStart && t <= _viewStart + _viewDuration &&
                (!moving || !_keys.Contains((row, key)))) : Enumerable.Empty<double>()));
    private Rect TimeHeader => new(Names, _scrollY, Math.Max(0, Bounds.Width - Names), Header);
    private void DrawRuler(DrawingContext context)
    {
        var lane = new Rect(Names, HeaderBottom, Math.Max(0, Bounds.Width - Names),
            Math.Max(0, Bounds.Height - HeaderBottom));
        DrawTimeGrid(context, lane, RulerTimes().Select(X));
    }
    private void DrawRulerHeader(DrawingContext context) => DrawTimeHeader(context, TimeHeader,
        RulerTimes().Select(t => (X(t), t.ToString("0.######", CultureInfo.InvariantCulture) + "s")),
        EditorTimeRuler.MinorTicks(_viewStart, _viewDuration, Span).Select(X));
    private void DrawPlayhead(DrawingContext context)
    {
        double seconds = _dragging ? _dragAnchor + _dragDelta : _position;
        if (seconds < _viewStart || seconds > _viewStart + _viewDuration) return;
        DrawTimeCursor(context, TimeHeader, Bounds.Height, X(seconds),
            seconds.ToString("0.000", CultureInfo.InvariantCulture) + "s");
    }
}