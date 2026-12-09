using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorCanvas2D : Grid
{
    private readonly XyvCamera2D _camera = new();
    private readonly GridDrawing _grid;
    private readonly EditorCanvasLinks _links;
    private readonly NodeLayer _layer = new() { HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top };
    private Rect _extent = new(0, 0, 1, 1);
    private bool _fitPending = true;
    private IPointer? _panPointer;
    private Point _last;
    internal event Action? ViewChanged;
    internal double ZoomPercent => _camera.Scale * 100;

    public EditorCanvas2D()
    {
        ClipToBounds = true; Focusable = true; Background = EditorTheme.PanelBg;
        _grid = new GridDrawing(_camera) { IsHitTestVisible = false };
        Children.Add(_grid);
        _links = new EditorCanvasLinks(this) { IsHitTestVisible = false };
        Children.Add(_links);
        Children.Add(_layer);
        SizeChanged += (_, _) => ResizeView();
        PointerCaptureLost += (_, _) => _panPointer = null;
    }
    internal void SetItems(IEnumerable<(Control Item, Rect Area)> items)
    {
        _layer.Children.Clear(); _layer.Origin = default;
        foreach (var (item, area) in items)
        {
            item.Width = area.Width; item.Height = area.Height;
            Canvas.SetLeft(item, area.X); Canvas.SetTop(item, area.Y);
            _layer.Children.Add(item);
        }
        ResizeLayer();
        if (_fitPending) ResizeView(); else Publish();
    }
    internal void FitAll() { _fitPending = true; ResizeView(); }
    internal void ResetZoom() { _camera.ResetScale(); Publish(); }
    internal void ResetViewAtOrigin()
    {
        _fitPending = false;
        _camera.ResetScale();
        var origin = ToScreen(new Point(0, 0));
        _camera.Pan(-origin.X, -origin.Y); Publish();
    }
    internal void ToggleGrid() { _grid.IsVisible = !_grid.IsVisible; }
    internal void Reveal(Control item)
    {
        if (!_layer.Children.Contains(item) || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var area = AreaOf(item);
        var start = _camera.ToScreen(new(area.X, area.Y));
        double w = item.Width * _camera.Scale, h = item.Height * _camera.Scale;
        if (start.X >= 0 && start.Y >= 0 && start.X + w <= Bounds.Width && start.Y + h <= Bounds.Height) return;
        _camera.Pan(Bounds.Width / 2 - start.X - w / 2, Bounds.Height / 2 - start.Y - h / 2);
        Publish();
    }
    private void ResizeView()
    {
        if (Bounds.Width <= 48 || Bounds.Height <= 48) return;
        _camera.Resize(Bounds.Width, Bounds.Height);
        if (_fitPending)
        {
            var extent = ContentExtent;
            _camera.Fit(extent.X, extent.Y, extent.Width, extent.Height);
            if (_camera.Scale > 1) _camera.ResetScale();
            _fitPending = false;
        }
        Publish();
    }
    private void Publish()
    {
        var origin = _camera.ToScreen(new(_layer.Origin.X, _layer.Origin.Y));
        _layer.RenderTransformOrigin = new RelativePoint(0, 0, RelativeUnit.Relative);
        _layer.RenderTransform = new MatrixTransform(new Matrix(_camera.Scale, 0, 0, _camera.Scale, origin.X, origin.Y));
        _grid.InvalidateVisual(); _links.InvalidateVisual(); ViewChanged?.Invoke();
    }
    // Panel.Render 已密封；将网格绘制放在节点层下方的普通 Control。
    private sealed class GridDrawing(XyvCamera2D camera) : Control
    {
        public override void Render(DrawingContext context)
        {
            base.Render(context);
            if (Bounds.Width <= 0 || Bounds.Height <= 0) return;
            var plot = new Rect(Bounds.Size);
            using (context.PushClip(plot)) EditorCanvasGrid.Draw(context, plot, camera);
        }
    }
}