using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public readonly record struct XyvBounds(double Left, double Top, double Right, double Bottom)
{
    public XyvPoint Center => new((Left + Right) / 2, (Top + Bottom) / 2);
}

public sealed partial class XyvDocument
{
    public XyvBounds? LayerBounds(int index)
    {
        if (Visual is { } visual) return visual.LayerBounds(index);
        var range = _state.Ranges[index];
        if (range.VertexCount == 0) return null;
        var vertices = Mesh!.Vertices.Span.Slice(range.FirstVertex * 7, range.VertexCount * 7);
        double l = double.PositiveInfinity, t = l, r = double.NegativeInfinity, b = r;
        for (int i = 0; i < vertices.Length; i += 7)
        {
            var p = DocumentPoint(vertices, i);
            l = Math.Min(l, p.X); r = Math.Max(r, p.X);
            t = Math.Min(t, p.Y); b = Math.Max(b, p.Y);
        }
        return new(l, t, r, b);
    }

    public int PickLayer(XyvPoint point)
    {
        if (Visual is { } visual) return visual.PickLayer(point);
        if (Mesh is null) return -1;
        var vertices = Mesh.Vertices.Span;
        for (int layer = _state.Ranges.Count - 1; layer >= 0; layer--)
        {
            var range = _state.Ranges[layer];
            int end = (range.FirstVertex + range.VertexCount) * 7;
            for (int i = range.FirstVertex * 7; i < end; i += 21)
                if (vertices[i + 6] > 0 && Contains(point, DocumentPoint(vertices, i),
                    DocumentPoint(vertices, i + 7), DocumentPoint(vertices, i + 14))) return layer;
        }
        return -1;
    }

    private XyvPoint DocumentPoint(ReadOnlySpan<float> v, int i) =>
        new(ViewBox.CenterX + (double)v[i] * ViewBox.Extent,
            ViewBox.CenterY + (double)v[i + 1] * ViewBox.Extent);

    private static bool Contains(XyvPoint p, XyvPoint a, XyvPoint b, XyvPoint c)
    {
        static double Cross(XyvPoint x, XyvPoint y, XyvPoint z) =>
            (y.X - x.X) * (z.Y - x.Y) - (y.Y - x.Y) * (z.X - x.X);
        if (Cross(a, b, c) == 0) return false;
        double ab = Cross(a, b, p), bc = Cross(b, c, p), ca = Cross(c, a, p);
        return (ab >= 0 && bc >= 0 && ca >= 0) || (ab <= 0 && bc <= 0 && ca <= 0);
    }
}