using Avalonia;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal static class EditorCanvasLinkRouting
{
    internal static Point[][] Arrange(IReadOnlyList<(Point From, Point To)> links, IEnumerable<Rect> items)
    {
        var endpoints = links.Select(l => new XylLinkEndpoints(new(l.From.X, l.From.Y), new(l.To.X, l.To.Y))).ToArray();
        var areas = items.Select(r => new XylLinkArea(r.Left, r.Top, r.Right, r.Bottom)).ToArray();
        return XylMathLinkRouting.Arrange(endpoints, areas)
            .Select(route => route.Select(p => new Point(p.X, p.Y)).ToArray()).ToArray();
    }
}