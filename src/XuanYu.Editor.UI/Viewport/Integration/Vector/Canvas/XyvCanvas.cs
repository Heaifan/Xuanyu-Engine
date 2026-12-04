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
    private SvgViewBox _box = new(0, 0, XyvDocument.A4LandscapeWidth, XyvDocument.A4LandscapeHeight);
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
        NavigatorChanged?.Invoke();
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
            // SVG viewBox 是导出边界，不等于可编辑工作区；小资产不应被强制放大到铺满视口。
            var page = PageBounds;
            double w = Math.Max(page.Width, XyvDocument.A4LandscapeWidth);
            double h = Math.Max(page.Height, XyvDocument.A4LandscapeHeight);
            var workspace = new Rect(page.Center.X-w/2,page.Center.Y-h/2,w,h);
            if (_animationExtent is { } extent) workspace=workspace.Union(extent);
            return (_gestureDrawing ?? _drawing)?.Bounds is { } b ? workspace.Union(b) : workspace;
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