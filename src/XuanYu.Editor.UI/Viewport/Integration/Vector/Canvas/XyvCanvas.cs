using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Xyv;
using XuanYu.Render;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas : Control
{
    private const double Ruler = 42;
    private readonly XyvCamera2D _camera = new();
    private SvgViewBox _box = new(0, 0, 100, 100);
    private XyvNativeScene? _drawing;
    private bool _fitPending = true;
    private Rect? _animationExtent;
    private IPointer? _panPointer;
    private Point _last;
    public bool ShowGrid { get; private set; } = true;
    public double ZoomPercent => _camera.Scale * 100;
    public event Action? ViewChanged;

    public XyvCanvas()
    {
        Focusable = true;
        ClipToBounds = true;
        SizeChanged += (_, _) => { CancelGesture(); ResizeCamera(); };
        PointerCaptureLost += (_, _) => { _panPointer = null; if(!_releasePathCapture) CancelGesture(); };
        LostFocus += (_, _) => CancelGesture();
    }

    public void SetDocument(SvgViewBox box, XyvNativeScene? drawing, bool reset, bool animationFrame = false)
    {
        if (reset || !box.Equals(_box) || !animationFrame) _animationExtent = null;
        _box = box; _drawing = drawing;
        if (animationFrame && drawing?.Bounds is { } bounds)
            _animationExtent = (_animationExtent ?? PageBounds).Union(bounds);
        if (reset) { _fitPending = true; ResizeCamera(); }
        else InvalidateVisual();
    }

    public void ToggleGrid() { ShowGrid = !ShowGrid; InvalidateVisual(); }
    public void ResetZoom() { _camera.ResetScale(); Publish(); }
    public void FitAll() { _fitPending = true; ResizeCamera(); }

    private Rect Plot => new(Ruler, 24, Math.Max(0, Bounds.Width - Ruler), Math.Max(0, Bounds.Height - 24));

    private void ResizeCamera()
    {
        var plot = Plot;
        if (plot.Width <= 48 || plot.Height <= 48) { _fitPending = true; return; }
        _camera.Resize(plot.Width, plot.Height);
        if (_fitPending)
        {
            var b = WorkspaceBounds;
            _camera.Fit(b.X, b.Y, Math.Max(b.Width, 1e-6), Math.Max(b.Height, 1e-6));
            _fitPending = false;
        }
        Publish();
    }

    private Rect PageBounds => new(_box.X, _box.Y, _box.Width, _box.Height);

    public Rect WorkspaceBounds
    {
        get
        {
            var page = _animationExtent ?? PageBounds;
            return (_gestureDrawing ?? _drawing)?.Bounds is { } b ? page.Union(b) : page;
        }
    }

    private void ConstrainView()
    {
        var area = WorkspaceBounds;
        double fit = Math.Min(Math.Max(1, Plot.Width - 48) / area.Width,
            Math.Max(1, Plot.Height - 48) / area.Height);
        _camera.Constrain(new(area.Left, area.Top, area.Right, area.Bottom),
            Math.Clamp(fit / 2, .000001, 1000000));
    }

    private Point Project(double x, double y)
    {
        var p = _camera.ToScreen(new(x, y));
        return new(p.X + Ruler, p.Y + 24);
    }

    private void Publish() { ConstrainView(); InvalidateVisual(); ViewChanged?.Invoke(); }
}