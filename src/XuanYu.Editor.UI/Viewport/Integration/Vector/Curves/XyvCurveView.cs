using Avalonia;
using Avalonia.Controls;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed record XyvDisplayedCurve(int Source, int Component, XyvCurveSeries Curve);

internal sealed partial class XyvCurveView : Control
{
    private IReadOnlyList<XyvDisplayedCurve> _series = [];
    private double _duration, _position, _time, _value, _timeSpan = 1, _valueSpan = 1, _zoom = 1;
    private Point? _pan;
    private Rect Plot => new(62, 30, Math.Max(1, Bounds.Width - 78), Math.Max(1, Bounds.Height - 56));
    public event Action<double>? Seek;
    public event Action<int, double, bool>? KeySelected;
    private readonly HashSet<(int Source, double Seconds)> _selectedTimes = [];
    public void SetSelected(IEnumerable<(int Source, double Seconds)> times)
    { _selectedTimes.Clear(); _selectedTimes.UnionWith(times); InvalidateVisual(); }

    public XyvCurveView()
    {
        ClipToBounds = true; Focusable = true;
        PointerCaptureLost += (_, _) => EndCurveGesture();
        DetachedFromVisualTree += (_, _) => EndCurveGesture();
        _curveEdgeTimer.Tick += (_, _) => AdvanceCurveEdge();
    }

    public void Bind(IReadOnlyList<XyvDisplayedCurve> series, double duration)
    {
        EndCurveGesture(); _selectedTimes.Clear(); _series = series; _duration = duration; Fit();
    }
    public void SetPosition(double seconds)
    {
        _position = seconds;
        if (IsVisible) InvalidateVisual();
    }
    public void RevealTime(double seconds)
    { if (seconds < _time || seconds > _time + _timeSpan) { _time = seconds - _timeSpan / 2; InvalidateVisual(); } }
    public void Fit()
    {
        var points = _series.SelectMany(s => s.Curve.Points).ToArray();
        double first = points.Length == 0 ? 0 : points.Min(p => p.Seconds);
        double last = points.Length == 0 ? _duration : points.Max(p => p.Seconds);
        double low = points.Length == 0 ? 0 : points.Min(p => p.Value);
        double high = points.Length == 0 ? 1 : points.Max(p => p.Value);
        _timeSpan = Math.Max(.001, last - first) * 1.12;
        _valueSpan = high == low ? Math.Max(1, Math.Abs(low) * .2) : (high - low) * 1.2;
        _time = first + (last - first) / 2 - _timeSpan / 2;
        _value = low + (high - low) / 2 - _valueSpan / 2;
        _zoom = 1; InvalidateVisual();
    }
    private Point Screen(double seconds, double value) => new(Plot.X + (seconds - _time) / _timeSpan * Plot.Width,
        Plot.Bottom - (value - _value) / _valueSpan * Plot.Height);
    private double TimeAt(double x) => _time + (x - Plot.X) / Plot.Width * _timeSpan;
    private double ValueAt(double y) => _value + (Plot.Bottom - y) / Plot.Height * _valueSpan;
    private IEnumerable<double> RulerTimes() => XyvTimeInput.Ticks(_time, _timeSpan, Plot.Width);
    private double SnapTime(double seconds, bool enabled, bool moving = false) => XyvTimeInput.Snap(seconds, enabled,
        _timeSpan / Plot.Width, RulerTimes().Where(t => t >= 0 && t <= _duration),
        _series.SelectMany(s => s.Curve.Keys.Where(k => k.Seconds >= _time && k.Seconds <= _time + _timeSpan &&
            (!moving || !_selectedTimes.Contains((s.Source, k.Seconds)))).Select(k => k.Seconds)).Distinct());
    public void ZoomCentered(double factor) => Zoom(Plot.Center, factor);
    private void Zoom(Point anchor, double factor)
    {
        double zoom = Math.Clamp(_zoom * factor, 1d / 64, 1024);
        double ratio = _zoom / zoom, time = TimeAt(anchor.X), value = ValueAt(anchor.Y);
        _time = time + (_time - time) * ratio; _value = value + (_value - value) * ratio;
        _timeSpan *= ratio; _valueSpan *= ratio; _zoom = zoom; InvalidateVisual();
    }
}