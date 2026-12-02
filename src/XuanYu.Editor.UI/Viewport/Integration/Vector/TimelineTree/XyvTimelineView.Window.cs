using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using System.Globalization;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvTimelineView
{
    private double _viewStart, _viewDuration = 1;
    public void RevealTime(double seconds)
    { if (seconds < _viewStart || seconds > _viewStart + _viewDuration) SetTimeWindow(seconds - _viewDuration / 2, _viewDuration); }
    public void FitTime() => SetTimeWindow(0, _duration);
    public void ZoomTime(double factor) => ZoomAt(factor, Time(Names + Pad + Span / 2), .5);
    private void SetTimeWindow(double start, double duration)
    {
        _viewDuration = Math.Clamp(duration, _duration / 256, _duration);
        _viewStart = Math.Clamp(start, 0, _duration - _viewDuration);
        InvalidateVisual();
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
        if (x < Names || _dragging || _boxing || _scrubbing) return;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            double fraction = Math.Clamp((x - Names - Pad) / Span, 0, 1);
            ZoomAt(Math.Pow(.8, e.Delta.Y), _viewStart + fraction * _viewDuration, fraction);
        }
        else if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            SetTimeWindow(_viewStart - e.Delta.Y * _viewDuration * .15, _viewDuration);
        else return;
        e.Handled = true;
    }
    private IEnumerable<double> RulerTimes() => XyvTimeInput.Ticks(_viewStart, _viewDuration, Span);
    private double SnapTime(double seconds, bool enabled, bool moving = false) => XyvTimeInput.Snap(seconds, enabled,
        _viewDuration / Span, RulerTimes(), _channels.SelectMany((c, row) =>
            TrackVisible(row) ? c.KeySeconds.Where((t, key) => t >= _viewStart && t <= _viewStart + _viewDuration &&
                (!moving || !_keys.Contains((row, key)))) : Enumerable.Empty<double>()));
    private void DrawRuler(DrawingContext context)
    {
        foreach (double t in RulerTimes())
        {
            double x = X(t);
            context.DrawLine(Line, new Point(x, HeaderBottom), new Point(x, Math.Max(HeaderBottom, Bounds.Height)));
        }
    }
    private void DrawRulerHeader(DrawingContext context)
    {
        context.FillRectangle(EditorTheme.PanelBg, new Rect(Names, _scrollY, Math.Max(0, Bounds.Width - Names), Header));
        foreach (double t in RulerTimes())
        {
            var text = MakeText(t.ToString("0.######", CultureInfo.InvariantCulture) + "s", 12);
            double x = Math.Clamp(X(t) - text.Width / 2, Names, Math.Max(Names, Bounds.Width - text.Width - 2));
            context.DrawText(text, new Point(x, _scrollY + 5));
        }
    }
    private void DrawPlayhead(DrawingContext context)
    {
        double seconds = _dragging ? _dragAnchor + _dragDelta : _position;
        if (seconds < _viewStart || seconds > _viewStart + _viewDuration) return;
        double head = X(seconds);
        context.DrawLine(Playhead, new Point(head, HeaderBottom - 8), new Point(head, Bounds.Height));
        var marker = new StreamGeometry();
        using (var g = marker.Open())
        { g.BeginFigure(new Point(head - 5, HeaderBottom - 9), true); g.LineTo(new Point(head + 5, HeaderBottom - 9));
          g.LineTo(new Point(head, HeaderBottom)); g.EndFigure(true); }
        context.DrawGeometry(HeadBrush, null, marker);
        DrawHeadTime(context, head, seconds);
    }
}