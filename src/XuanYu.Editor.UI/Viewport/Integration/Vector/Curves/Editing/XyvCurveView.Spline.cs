using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Xyv;
using Spline = XuanYu.Editor.Xyv.XyvDocument.Spline;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCurveView
{
    private (int Source, int Segment, Spline Value)? _splineTarget;
    private sealed record SplineDrag(XyvCurvePoint A, XyvCurvePoint B, int Handle, Point Start, Spline Original, IPointer Pointer);
    private SplineDrag? _splineDrag;
    private Spline _splineDraft;
    private IReadOnlyList<XyvCurveSeries>? _splinePreview;
    public Func<bool>? CanEditCurve { get; set; }
    public Func<int, int, Spline, IReadOnlyList<XyvCurveSeries>>? PreviewSpline { get; set; }
    public event Action<int, int, Spline>? SplineEdited;
    public void SetSplineTarget(int source, int segment, Spline? spline)
    {
        CancelSplineDrag(); _splineTarget = spline is { } value ? (source, segment, value) : null; InvalidateVisual();
    }
    public void KeepView(Action action)
    {
        var view = (_time, _value, _timeSpan, _valueSpan, _zoom);
        try { action(); }
        finally { (_time, _value, _timeSpan, _valueSpan, _zoom) = view; InvalidateVisual(); }
    }
    private IEnumerable<(XyvCurvePoint A, XyvCurvePoint B, int Handle, Point Position)> Handles()
    {
        if (_splineTarget is not { } target || _keyDrag is not null || _batchDrag is not null) yield break;
        var s = _splineDrag is null ? target.Value : _splineDraft;
        foreach (var entry in _series.Where(e => e.Source == target.Source))
        {
            var keys = entry.Curve.Keys; if (target.Segment + 1 >= keys.Count) continue;
            var a = keys[target.Segment]; var b = keys[target.Segment + 1];
            yield return (a, b, 0, HandlePosition(a, b, s.X1, s.Y1));
            yield return (a, b, 1, HandlePosition(a, b, s.X2, s.Y2));
        }
    }
    private Point HandlePosition(XyvCurvePoint a, XyvCurvePoint b, double x, double y) =>
        Screen(a.Seconds + (b.Seconds - a.Seconds) * x, a.Value + (b.Value - a.Value) * y);
    private void DrawSplineHandles(DrawingContext context)
    {
        foreach (var h in Handles())
        {
            var anchor = h.Handle == 0 ? h.A : h.B;
            context.DrawLine(new Pen(Head, 1), Screen(anchor.Seconds, anchor.Value), h.Position);
            var fill = _splineDrag?.Handle == h.Handle ? Head : EditorTheme.PanelBg;
            context.DrawEllipse(fill, new Pen(Head, 2), new Rect(h.Position.X - 4.5, h.Position.Y - 4.5, 9, 9));
        }
    }
    private bool TryBeginSpline(Point p, PointerPressedEventArgs e, bool overKey)
    {
        if (CanEditCurve?.Invoke() != true || _splineTarget is not { } target || e.KeyModifiers.HasFlag(KeyModifiers.Shift)) return false;
        if (overKey && !e.KeyModifiers.HasFlag(KeyModifiers.Alt)) return false;
        double DistanceSquared(Point q) => (q.X - p.X) * (q.X - p.X) + (q.Y - p.Y) * (q.Y - p.Y);
        var hit = Handles().Where(h => Plot.Contains(h.Position) && DistanceSquared(h.Position) <= 81)
            .OrderBy(h => DistanceSquared(h.Position)).ToArray();
        if (hit.Length == 0) return false;
        Seek?.Invoke(_position);
        var h = hit[0]; _splineDraft = target.Value;
        _splineDrag = new(h.A, h.B, h.Handle, p, target.Value, e.Pointer); e.Pointer.Capture(this); return true;
    }
    private void UpdateSplineDrag(Point p)
    {
        if (_splineDrag is not { } drag || _splineTarget is not { } target) return;
        var s = drag.Original;
        double dx = (TimeAt(p.X) - TimeAt(drag.Start.X)) / (drag.B.Seconds - drag.A.Seconds);
        double dv = drag.B.Value - drag.A.Value;
        double dy = dv == 0 ? 0 : (ValueAt(p.Y) - ValueAt(drag.Start.Y)) / dv;
        double Clamp(double x) => Math.Clamp(x, 0, 1);
        var next = drag.Handle == 0 ? s with { X1 = Clamp(s.X1 + dx), Y1 = Clamp(s.Y1 + dy) } :
            s with { X2 = Clamp(s.X2 + dx), Y2 = Clamp(s.Y2 + dy) };
        if (next == _splineDraft) return;
        _splineDraft = next; _splinePreview = PreviewSpline?.Invoke(target.Source, target.Segment, next); InvalidateVisual();
    }
    private void FinishSplineDrag(PointerReleasedEventArgs e)
    {
        UpdateSplineDrag(e.GetPosition(this)); var target = _splineTarget!.Value; var draft = _splineDraft;
        EndCurveGesture(); e.Handled = true;
        if (draft != target.Value) SplineEdited?.Invoke(target.Source, target.Segment, draft);
    }
    private void CancelSplineDrag()
    {
        var pointer = _splineDrag?.Pointer; _splineDrag = null; _splinePreview = null;
        if (pointer?.Captured == this) pointer.Capture(null);
        InvalidateVisual();
    }
}