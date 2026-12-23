using Avalonia;
using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorCanvas2D
{
    internal Rect ContentExtent => _links.ExpandExtent(_extent);
    internal Rect VisibleArea => new(ToDocument(new Point(0, 0)), ToDocument(new Point(Bounds.Width, Bounds.Height)));
    internal IEnumerable<Rect> ItemAreas => _layer.Children.Select(AreaOf);
    internal IReadOnlyList<(Point From, Point To)> Connections { get; private set; } = [];
    internal int SelectedConnection { get; private set; } = -1;
    internal bool SpreadConnections { get; init; }
    internal bool BackgroundContextMenu { get; init; }
    internal IReadOnlyList<Point> ConnectionRoute(int index) => _links.Route(index);
    internal bool GridVisible => _grid.IsVisible;
    internal event Action<int, bool>? ConnectionPressed;
    internal event Action? ConnectionDeleteRequested;
    internal string? ConnectionHint { get; set; }
    internal void SelectConnection(int index)
    {
        if (SelectedConnection == index) return;
        SelectedConnection = index;
        _links.InvalidateVisual(); ViewChanged?.Invoke();
    }
    internal Point ToDocument(Point point)
    { var p = _camera.ToDocument(new(point.X, point.Y)); return new(p.X, p.Y); }
    internal Point ToScreen(Point point)
    { var p = _camera.ToScreen(new(point.X, point.Y)); return new(p.X, p.Y); }
    internal void CenterOn(Point point)
    {
        var screen = ToScreen(point);
        _camera.Pan(Bounds.Width / 2 - screen.X, Bounds.Height / 2 - screen.Y); Publish();
    }
    internal void ZoomBy(double factor)
    { _camera.ZoomAt(new(Bounds.Width / 2, Bounds.Height / 2), factor); Publish(); }
    internal void SetConnections(IEnumerable<(Point From, Point To)> links, bool preview = false)
    {
        Connections = links.ToArray(); SelectedConnection = -1;
        _links.UpdateRoutes(preview);
        _links.InvalidateVisual(); ViewChanged?.Invoke();
    }
    private sealed class NodeLayer : Canvas
    {
        internal Point Origin { get; set; }
    }
    internal static Rect AreaOf(Control item)
    {
        var origin = item.Parent is NodeLayer layer ? layer.Origin : default;
        return new Rect(Canvas.GetLeft(item) + origin.X, Canvas.GetTop(item) + origin.Y, item.Width, item.Height);
    }
    internal void MoveItem(Control item, Point point)
    {
        Canvas.SetLeft(item, point.X - _layer.Origin.X); Canvas.SetTop(item, point.Y - _layer.Origin.Y);
        ResizeLayer(); Publish();
    }
    private void ResizeLayer()
    {
        var areas = _layer.Children.Select(AreaOf).ToArray();
        _extent = areas.Length == 0 ? new Rect(0, 0, 1, 1) : areas[0];
        foreach (var area in areas.Skip(1)) _extent = _extent.Union(area);
        // 逻辑坐标允许为负；节点层使用局部非负坐标，保证布局与命中测试。
        _layer.Origin = _extent.TopLeft;
        for (int i = 0; i < areas.Length; i++)
        {
            Canvas.SetLeft(_layer.Children[i], areas[i].X - _layer.Origin.X);
            Canvas.SetTop(_layer.Children[i], areas[i].Y - _layer.Origin.Y);
        }
        _layer.Width = _extent.Width; _layer.Height = _extent.Height;
    }
}