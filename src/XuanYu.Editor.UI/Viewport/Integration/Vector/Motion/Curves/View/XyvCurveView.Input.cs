using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Input;
using Avalonia.Threading;
using XuanYu.Editor.Xyv;
namespace XuanYu.Editor.UI;
internal sealed partial class XyvCurveView
{
    private readonly DispatcherTimer _curveEdgeTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private bool _curveScrub;
    private double _curvePointerX;
    private const double CurveHitRadius = 11;
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e); var p = e.GetPosition(this);
        if (p.X < Plot.X || p.X > Plot.Right || p.Y < Plot.Y || p.Y > Bounds.Height) return;
        var buttons = e.GetCurrentPoint(this).Properties;
        Focus(); _curveModifiers = e.KeyModifiers;
        if (buttons.IsRightButtonPressed) { RequestKeyMenu(p); e.Handled = true; return; }
        if (buttons.IsMiddleButtonPressed)
        { _pan = p; e.Pointer.Capture(this); e.Handled = true; }
        else if (buttons.IsLeftButtonPressed)
        {
            var key = HitCurveKey(p);
            if (Plot.Contains(p) && TryBeginSpline(p, e, key.HasValue)) { e.Handled = true; return; }
            if (key is { } hit)
            {
                bool multi = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
                KeySelected?.Invoke(hit.Source, hit.Seconds, multi);
                Seek?.Invoke(hit.Seconds);
                if (!multi && !BeginBatchDrag(hit.Seconds, p, e)) BeginKeyDrag(hit.Source, hit.Component, hit.Key, p, e);
                e.Handled = true; return;
            }
            _curveScrub = true; _curvePointerX = p.X; e.Pointer.Capture(this); SeekCurve(p.X);
            _curveEdgeTimer.Start(); e.Handled = true;
        }
    }
    private (int Source, int Component, int Key, double Seconds)? HitCurveKey(Point p)
    {
        double best = CurveHitRadius * CurveHitRadius; (int Source, int Component, int Key, double Seconds)? hit = null;
        foreach (var entry in _series)
        for (int k = 0; k < entry.Curve.Keys.Count; k++)
        {
            var key = entry.Curve.Keys[k];
            var q = Screen(key.Seconds, key.Value);
            if (!Plot.Contains(q)) continue;
            double dx = q.X - p.X, dy = q.Y - p.Y, distance = dx * dx + dy * dy;
            if (distance <= best) { best = distance; hit = (entry.Source, entry.Component, k, key.Seconds); }
        }
        return hit;
    }
    private void SeekCurve(double x) => Seek?.Invoke(Math.Clamp(SnapTime(TimeAt(Math.Clamp(x, Plot.X, Plot.Right)), SnapSeconds || _curveModifiers.HasFlag(KeyModifiers.Shift)), 0, _duration));
    private void AdvanceCurveEdge()
    {
        if (_batchDrag is not null) { AdvanceBatchEdge(); return; }
        if (!_curveScrub && (_keyDrag is null || !_keyMoved || _curveModifiers.HasFlag(KeyModifiers.Alt) || _keyDrag.Limits.First == _keyDrag.Limits.Last)) return;
        double next = XyvAnimationEdgeScroll.Advance(_time, _timeSpan, _duration, (_curvePointerX - Plot.X) / Plot.Width, .033);
        if (next == _time) return;
        _time = next; InvalidateVisual();
        if (_keyDrag is not null) UpdateKeyDrag(new Point(_curvePointerX, _curvePointerY), _curveModifiers);
        else SeekCurve(_curvePointerX);
    }
    private void EndCurveGesture()
    { _curveEdgeTimer.Stop(); _pan = null; _curveScrub = false; CancelKeyDrag(); CancelSplineDrag(); CancelBatchDrag(); }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e); var p = e.GetPosition(this); _curveModifiers = e.KeyModifiers;
        if (_splineDrag is not null) { UpdateSplineDrag(p); e.Handled = true; return; }
        if (_batchDrag is not null) { UpdateBatchDrag(p); e.Handled = true; return; }
        if (_keyDrag is not null) { UpdateKeyDrag(p, e.KeyModifiers); e.Handled = true; return; }
        if (_curveScrub) { _curvePointerX = p.X; SeekCurve(p.X); e.Handled = true; return; }
        if (_pan is not { } previous) return;
        _time -= (p.X - previous.X) / Plot.Width * _timeSpan;
        _value += (p.Y - previous.Y) / Plot.Height * _valueSpan;
        _pan = p; InvalidateVisual(); e.Handled = true;
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); _curveModifiers = e.KeyModifiers;
        if (_splineDrag is not null) { FinishSplineDrag(e); return; }
        if (_batchDrag is not null) { FinishBatchDrag(e); return; }
        if (_keyDrag is not null) { FinishKeyDrag(e); return; }
        if (_pan is null && !_curveScrub) return;
        if (_curveScrub) SeekCurve(e.GetPosition(this).X);
        EndCurveGesture(); e.Pointer.Capture(null); e.Handled = true;
    }
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e); var p = e.GetPosition(this);
        if (_splineDrag is not null || _batchDrag is not null || _keyDrag is not null || _curveScrub || _pan is not null || !Plot.Contains(p)) return;
        Zoom(p, Math.Pow(1.2, e.Delta.Y)); e.Handled = true;
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); if (e.Handled) return;
        if (_splineDrag is not null || _batchDrag is not null || _keyDrag is not null)
        { if (e.Key == Key.Escape) EndCurveGesture(); e.Handled = true; return; }
        if (!MatchesShortcut("view.fit", e) || _curveScrub || _pan is not null) return;
        Fit(); e.Handled = true; }
}