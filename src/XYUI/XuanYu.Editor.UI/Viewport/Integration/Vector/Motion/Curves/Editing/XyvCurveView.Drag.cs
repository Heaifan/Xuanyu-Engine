using Avalonia;
using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCurveView
{
    private sealed record CurveDrag(int Source, int Component, int Key, Point Start, double StartTime,
        double StartValue, XyvCurveKeyLimits Limits);
    private CurveDrag? _keyDrag;
    private IPointer? _keyPointer;
    private XyvCurvePoint _dragTarget;
    private IReadOnlyList<XyvCurveSeries>? _dragSeries;
    private bool _keyMoved;
    public Func<int, int, int, XyvCurveKeyLimits?>? KeyLimits { get; set; }
    public Func<int, int, int, XyvCurveKeyLimits, XyvCurvePoint, IReadOnlyList<XyvCurveSeries>>? PreviewKey { get; set; }
    public event Action<int, int, int, XyvCurvePoint>? KeyEdited;

    private void BeginKeyDrag(int source, int component, int key, Point p, PointerPressedEventArgs e)
    {
        if (KeyLimits?.Invoke(source, component, key) is not { } limits) return;
        _keyDrag = new(source, component, key, p, TimeAt(p.X), ValueAt(p.Y), limits);
        _dragTarget = limits.Original; _keyMoved = false; _curvePointerX = p.X;
        _curvePointerY = p.Y; _curveModifiers = e.KeyModifiers;
        _keyPointer = e.Pointer; e.Pointer.Capture(this); _curveEdgeTimer.Start();
    }
    private double _curvePointerY;
    private KeyModifiers _curveModifiers;
    private void UpdateKeyDrag(Point p, KeyModifiers modifiers)
    {
        if (_keyDrag is not { } drag) return;
        _curvePointerX = p.X; _curvePointerY = p.Y; _curveModifiers = modifiers;
        if (!_keyMoved && Math.Abs(p.X - drag.Start.X) < 4 && Math.Abs(p.Y - drag.Start.Y) < 4) return;
        _keyMoved = true;
        double seconds = modifiers.HasFlag(KeyModifiers.Alt) ? drag.Limits.Original.Seconds :
            drag.Limits.Original.Seconds + TimeAt(p.X) - drag.StartTime;
        double value = modifiers.HasFlag(KeyModifiers.Control) ? drag.Limits.Original.Value :
            drag.Limits.Original.Value + ValueAt(p.Y) - drag.StartValue;
        if (!modifiers.HasFlag(KeyModifiers.Alt)) seconds = SnapTime(seconds, SnapSeconds || modifiers.HasFlag(KeyModifiers.Shift), true);
        var target = drag.Limits.Constrain(seconds, value);
        if (target == _dragTarget) return;
        _dragTarget = target;
        _dragSeries = PreviewKey?.Invoke(drag.Source, drag.Component, drag.Key, drag.Limits, target);
        InvalidateVisual();
    }
    private XyvCurveSeries DisplayCurve(XyvDisplayedCurve entry)
    {
        if (_splineTarget is { } spline && spline.Source == entry.Source && _splinePreview is { } preview) return preview[entry.Component];
        if (_batchPreview is { } batches && batches.TryGetValue(entry.Source, out var batch)) return batch[entry.Component];
        return _keyDrag is { } drag && drag.Source == entry.Source && _dragSeries is { } series ? series[entry.Component] : entry.Curve;
    }
    private bool IsDisplayedKeySelected(int source, int key, double seconds) =>
        _batchDrag is { } moving && moving.Keys.TryGetValue(source, out var batch) && batch.Contains(key) ||
        _keyDrag is { } drag && drag.Source == source && drag.Key == key || _selectedTimes.Contains((source, seconds));
    private void FinishKeyDrag(PointerReleasedEventArgs e)
    {
        UpdateKeyDrag(e.GetPosition(this), e.KeyModifiers);
        var drag = _keyDrag!; var target = _dragTarget;
        bool commit = _keyMoved && target != drag.Limits.Original;
        EndCurveGesture(); e.Handled = true;
        if (!commit) return;
        var view = (_time, _value, _timeSpan, _valueSpan, _zoom);
        KeyEdited?.Invoke(drag.Source, drag.Component, drag.Key, target);
        (_time, _value, _timeSpan, _valueSpan, _zoom) = view; InvalidateVisual();
    }
    private void CancelKeyDrag()
    {
        var pointer = _keyPointer; _keyPointer = null; _keyDrag = null; _dragSeries = null; _keyMoved = false;
        if (pointer?.Captured == this) pointer.Capture(null);
        InvalidateVisual();
    }
}