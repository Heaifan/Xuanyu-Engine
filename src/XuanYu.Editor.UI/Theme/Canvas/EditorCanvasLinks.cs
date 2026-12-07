using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed class EditorCanvasLinks(EditorCanvas2D canvas) : Control
{
    private Point[][] _routes = [];
    internal void UpdateRoutes(bool preview) => _routes = canvas.SpreadConnections
        ? EditorCanvasLinkRouting.Arrange(canvas.Connections.Take(canvas.Connections.Count - (preview ? 1 : 0)).ToArray(), canvas.ItemAreas) : [];
    internal IReadOnlyList<Point> Route(int index) => index < _routes.Length ? _routes[index] : [];
    internal Rect ExpandExtent(Rect extent)
    {
        foreach (var route in _routes)
            foreach (var p in route) extent = extent.Union(new Rect(p.X, p.Y, 1, 1));
        return extent;
    }

    private static readonly IPen Line = new Pen(EditorTheme.Accent, 1.5);
    private static readonly IPen Selected = new Pen(EditorTheme.Accent, 3);
    private static readonly IPen Hit = new Pen(EditorTheme.Accent, 12);
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        using var clip = context.PushClip(new Rect(Bounds.Size));
        for (int i = 0; i < canvas.Connections.Count; i++)
            if (i != canvas.SelectedConnection) context.DrawGeometry(null, Line, Curve(i));
        if (canvas.SelectedConnection >= 0)
            context.DrawGeometry(null, Selected, Curve(canvas.SelectedConnection));
    }
    internal int HitTest(Point point)
    {
        if (canvas.SelectedConnection >= 0 && Curve(canvas.SelectedConnection).StrokeContains(Hit, point))
            return canvas.SelectedConnection;
        for (int i = canvas.Connections.Count - 1; i >= 0; i--)
            if (Curve(i).StrokeContains(Hit, point)) return i;
        return -1;
    }
    private StreamGeometry Curve(int index)
    {
        var (from, to) = canvas.Connections[index];
        Point a = canvas.ToScreen(from), b = canvas.ToScreen(to);
        double bend = Math.Max(24, Math.Abs(b.X - a.X) * .5);
        var curve = new StreamGeometry();
        using (var path = curve.Open())
        {
            path.BeginFigure(a, false);
            if (Route(index) is { Count: > 1 } route)
            {
                foreach (var point in route.Skip(1)) path.LineTo(canvas.ToScreen(point));
            }
            else path.CubicBezierTo(new Point(a.X + bend, a.Y), new Point(b.X - bend, b.Y), b);
            path.EndFigure(false);
        }
        return curve;
    }
}