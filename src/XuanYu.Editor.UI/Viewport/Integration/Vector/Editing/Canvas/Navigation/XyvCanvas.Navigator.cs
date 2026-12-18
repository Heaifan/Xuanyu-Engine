using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    internal event Action? NavigatorChanged;

    private XyvNavigatorMap NavigatorMap(Size size)
    {
        var extent = WorkspaceBounds;
        return XyvNavigatorMap.Fit(new(extent.Left, extent.Top, extent.Right, extent.Bottom), size.Width, size.Height);
    }
    internal void DrawNavigator(DrawingContext context, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0) return;
        var map = NavigatorMap(size);
        Point ProjectPoint(XyvPoint p) { var q = map.ToScreen(p); return new(q.X, q.Y); }
        Rect MapRect(Rect area) => new(ProjectPoint(new(area.Left,area.Top)),ProjectPoint(new(area.Right,area.Bottom)));
        using var clip = context.PushClip(new Rect(size));
        context.FillRectangle(EditorTheme.PanelHeaderBg, new Rect(size));
        context.DrawRectangle(EditorTheme.PanelBg, new Pen(EditorTheme.Border,1), MapRect(PageBounds));
        var transform = new Matrix(map.Scale,0,0,map.Scale,map.Origin.X,map.Origin.Y);
        (_gestureDrawing ?? _drawing)?.Draw(context, transform);
        var a = _camera.ToDocument(new(0,0));
        var b = _camera.ToDocument(new(Plot.Width,Plot.Height));
        context.DrawRectangle(null, new Pen(EditorTheme.Accent,1.5), new Rect(ProjectPoint(a),ProjectPoint(b)));
    }
    internal void NavigateTo(Point point, Size size)
    {
        if (IsWorkspaceGestureActive || size.Width <= 0 || size.Height <= 0) return;
        var target = NavigatorMap(size).ToDocument(new(point.X,point.Y));
        _camera.Pan((_camera.Center.X-target.X)*_camera.Scale, (_camera.Center.Y-target.Y)*_camera.Scale);
        Publish();
    }
}