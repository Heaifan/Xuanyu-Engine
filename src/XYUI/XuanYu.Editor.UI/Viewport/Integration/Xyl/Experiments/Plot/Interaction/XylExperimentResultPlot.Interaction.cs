using Avalonia;
using Avalonia.Input;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentResultPlot
{
    private IPointer? _drag;
    private Point _start, _current;
    private bool _box, _moved;
    private XylExperimentPlotRange _startX, _startY;

    private void WireInteraction()
    {
        PointerPressed += OnPlotPress; PointerMoved += OnPlotMove; PointerReleased += OnPlotRelease;
        PointerWheelChanged += OnPlotWheel; KeyDown += OnPlotKey;
        PointerExited += (_, _) => { _hover = null; InvalidateVisual(); };
        PointerCaptureLost += (_, _) => { _drag = null; _moved = false; InvalidateVisual(); };
    }

    internal void ZoomCenter(double factor) => Zoom(0.5, factor, false);
    internal void ResetView()
    { _x = _y = XylExperimentPlotRange.Full; _pinned = _hover = null; InvalidateVisual(); }
    internal void ToggleCrosshair() { _crosshair = !_crosshair; InvalidateVisual(); }
    internal bool Crosshair => _crosshair;

    private void Zoom(double anchor, double factor, bool vertical)
    {
        if (!_hasValues) return;
        if (vertical) { if (!_bars) _y = _y.Zoom(anchor, factor, MinYSpan); }
        else _x = _x.Zoom(anchor, factor, MinXSpan);
        _hover = null; InvalidateVisual();
    }

    private void OnPlotWheel(object? sender, PointerWheelEventArgs e)
    {
        if (!_hasValues || _drag is not null || !TryPlot(out var plot)) return;
        var p = e.GetPosition(this);
        if (!plot.Contains(p) || e.Delta.Y == 0) return;
        bool vertical = (e.KeyModifiers & KeyModifiers.Shift) != 0;
        Zoom(vertical ? (plot.Bottom - p.Y) / plot.Height : (p.X - plot.X) / plot.Width,
            Math.Pow(1.2, -e.Delta.Y), vertical);
        UpdateHover(plot, p); e.Handled = true;
    }

    private void OnPlotPress(object? sender, PointerPressedEventArgs e)
    {
        if (!_hasValues || _drag is not null || !TryPlot(out var plot) || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        var p = e.GetPosition(this);
        if (!plot.Contains(p)) return;
        Focus(); e.Handled = true;
        if (e.ClickCount == 2) { ResetView(); return; }
        _drag = e.Pointer; _start = _current = p; _startX = _x; _startY = _y;
        _box = (e.KeyModifiers & KeyModifiers.Shift) != 0; _moved = false;
        e.Pointer.Capture(this);
    }

    private void OnPlotMove(object? sender, PointerEventArgs e)
    {
        if (!_hasValues || !TryPlot(out var plot)) return;
        var p = e.GetPosition(this);
        if (_drag != e.Pointer) { if (_drag is null) UpdateHover(plot, p); return; }
        _current = p;
        if (Math.Abs(p.X - _start.X) > 4 || Math.Abs(p.Y - _start.Y) > 4) _moved = true;
        if (_moved && !_box)
        {
            _x = _startX.Pan((_start.X - p.X) / plot.Width);
            if (!_bars) _y = _startY.Pan((p.Y - _start.Y) / plot.Height);
        }
        _hover = null; InvalidateVisual(); e.Handled = true;
    }

    private void UpdateHover(Rect plot, Point p)
    {
        _hover = plot.Contains(p) ? IndexAt(plot, p) : null;
        InvalidateVisual();
    }

    private int? IndexAt(Rect plot, Point p) => _heat is not null ? HeatIndexAt(plot, p)
        : _seriesCount > 1 ? MultiIndexAt(plot, p) : _scatterX is not null ? NearestScatter(plot, p)
        : Math.Clamp((int)Math.Floor(_x.At((p.X - plot.X) / plot.Width) * _values.Count), 0, _values.Count - 1);
}