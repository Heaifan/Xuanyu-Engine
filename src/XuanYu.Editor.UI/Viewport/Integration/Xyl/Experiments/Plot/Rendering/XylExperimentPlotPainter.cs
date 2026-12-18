using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

// 屏幕、PNG 与 SVG 共用几何绘制；SVG 只记录现有图表使用的图元。
internal sealed class XylExperimentPlotPainter
{
    internal static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private readonly DrawingContext? _context;
    private readonly XElement? _root;
    private XElement? _target;
    private int _clip;
    internal double OffsetY { get; set; }
    internal XylExperimentPlotPainter(DrawingContext context) => _context = context;
    internal XylExperimentPlotPainter(XElement root) { _root = root; _target = root; }

    internal void DrawLine(Pen pen, Point from, Point to)
    {
        from = At(from); to = At(to);
        if (_context is { } context) { context.DrawLine(pen, from, to); return; }
        var node = new XElement(Svg + "line", A("x1", from.X), A("y1", from.Y), A("x2", to.X), A("y2", to.Y));
        Paint(node, null, pen); _target!.Add(node);
    }
    internal void DrawRectangle(IBrush? brush, Pen? pen, Rect rect)
    {
        rect = At(rect);
        if (_context is { } context) { context.DrawRectangle(brush, pen, rect); return; }
        var node = Rectangle(rect); Paint(node, brush, pen); _target!.Add(node);
    }
    internal void DrawEllipse(IBrush? brush, Pen? pen, Point center, double rx, double ry)
    {
        center = At(center);
        if (_context is { } context) { context.DrawEllipse(brush, pen, center, rx, ry); return; }
        var node = new XElement(Svg + "ellipse", A("cx", center.X), A("cy", center.Y), A("rx", rx), A("ry", ry));
        Paint(node, brush, pen); _target!.Add(node);
    }
    internal void DrawText(string value, FormattedText text, Point point)
    {
        point = At(point);
        if (_context is { } context) { context.DrawText(text, point); return; }
        var node = new XElement(Svg + "text", A("x", point.X), A("y", point.Y + 12), A("font-size", 12),
            A("font-family", "sans-serif"), value);
        Paint(node, EditorTheme.TextMain, null); _target!.Add(node);
    }
    internal void Clip(Rect rect, Action draw)
    {
        rect = At(rect);
        if (_context is { } context) { using (context.PushClip(rect)) draw(); return; }
        string id = "plot-clip-" + ++_clip;
        _root!.Add(new XElement(Svg + "defs", new XElement(Svg + "clipPath", A("id", id), Rectangle(rect))));
        var previous = _target!;
        var group = new XElement(Svg + "g", A("clip-path", $"url(#{id})")); previous.Add(group); _target = group;
        try { draw(); } finally { _target = previous; }
    }
    private Point At(Point p) => new(p.X, p.Y + OffsetY);
    private Rect At(Rect r) => new(r.X, r.Y + OffsetY, r.Width, r.Height);
    private static XAttribute A(string name, object value) => new(name, value);
    private static XElement Rectangle(Rect rect) => new(Svg + "rect", A("x", rect.X), A("y", rect.Y), A("width", rect.Width), A("height", rect.Height));
    private static void Paint(XElement node, IBrush? fill, Pen? pen)
    {
        Ink(node, "fill", fill); Ink(node, "stroke", pen?.Brush);
        if (pen is not null) node.Add(A("stroke-width", pen.Thickness));
    }
    private static void Ink(XElement node, string name, IBrush? brush)
    {
        if (brush is null) { node.Add(A(name, "none")); return; }
        var solid = (ISolidColorBrush)brush; var c = solid.Color;
        node.Add(A(name, $"#{c.R:X2}{c.G:X2}{c.B:X2}"), A(name + "-opacity", solid.Opacity * c.A / 255d));
    }
}