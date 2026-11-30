using Avalonia;
using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCurveView
{
    private sealed record BatchDrag(IReadOnlyDictionary<int, int[]> Keys, double Anchor, Point Start,
        double StartTime, double First, double Last, IPointer Pointer);
    private BatchDrag? _batchDrag;
    private double _batchDelta;
    private bool _batchMoved;
    private IReadOnlyDictionary<int, IReadOnlyList<XyvCurveSeries>>? _batchPreview;
    public Func<IReadOnlyDictionary<int, int[]>>? BatchSelection { get; set; }
    public Func<IReadOnlyDictionary<int, int[]>, (double First, double Last)>? BatchRange { get; set; }
    public Func<IReadOnlyDictionary<int, int[]>, double, IReadOnlyDictionary<int, IReadOnlyList<XyvCurveSeries>>>? PreviewBatch { get; set; }
    public event Action<double, double>? BatchEdited;
    private bool BeginBatchDrag(double anchor, Point p, PointerPressedEventArgs e)
    {
        if (CanEditCurve?.Invoke() != true || BatchSelection?.Invoke() is not { } keys || keys.Sum(pair => pair.Value.Length) < 2) return false;
        var range = BatchRange!.Invoke(keys);
        _batchDrag = new(keys, anchor, p, TimeAt(p.X), range.First, range.Last, e.Pointer);
        _batchDelta = 0; _batchMoved = false; _curvePointerX = p.X;
        e.Pointer.Capture(this); _curveEdgeTimer.Start(); return true;
    }
    private void UpdateBatchDrag(Point p)
    {
        if (_batchDrag is not { } drag) return;
        _curvePointerX = p.X;
        if (!_batchMoved && Math.Abs(p.X - drag.Start.X) < 4) return;
        _batchMoved = true;
        double seconds = SnapTime(drag.Anchor + TimeAt(p.X) - drag.StartTime, SnapSeconds || _curveModifiers.HasFlag(KeyModifiers.Shift), true);
        double delta = Math.Clamp(seconds - drag.Anchor, drag.First, drag.Last);
        if (delta == _batchDelta) return;
        _batchDelta = delta; _batchPreview = PreviewBatch?.Invoke(drag.Keys, delta); InvalidateVisual();
    }
    private void FinishBatchDrag(PointerReleasedEventArgs e)
    {
        UpdateBatchDrag(e.GetPosition(this)); double delta = _batchDelta, anchor = _batchDrag!.Anchor;
        EndCurveGesture(); e.Handled = true;
        if (delta != 0) KeepView(() => BatchEdited?.Invoke(delta, anchor + delta));
    }
    private void CancelBatchDrag()
    {
        var pointer = _batchDrag?.Pointer; _batchDrag = null; _batchPreview = null; _batchMoved = false; _batchDelta = 0;
        if (pointer?.Captured == this) pointer.Capture(null);
        InvalidateVisual();
    }
    private void AdvanceBatchEdge()
    {
        if (_batchDrag is not { } drag || !_batchMoved || drag.First == drag.Last) return;
        double next = XyvAnimationEdgeScroll.Advance(_time, _timeSpan, _duration, (_curvePointerX - Plot.X) / Plot.Width, .033);
        if (next == _time) return;
        _time = next; UpdateBatchDrag(new Point(_curvePointerX, drag.Start.Y)); InvalidateVisual();
    }
}