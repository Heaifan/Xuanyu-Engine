using System.Numerics;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public readonly record struct XyvSelectionFrame(XyvBounds Bounds, Matrix3x2 LocalToDocument)
{
    public XyvPoint Center => Project(Bounds.Center);
    public XyvPoint Project(XyvPoint p)
    {
        var v = Vector2.Transform(new((float)p.X, (float)p.Y), LocalToDocument);
        return new(v.X, v.Y);
    }
    public XyvPoint Local(XyvPoint p)
    {
        Matrix3x2.Invert(LocalToDocument, out var inverse);
        var v = Vector2.Transform(new((float)p.X, (float)p.Y), inverse);
        return new(v.X, v.Y);
    }
}

public sealed partial class XyvDocument
{
    public XyvSelectionFrame? SelectionFrame(int index)
    {
        if (Visual is { } visual) return visual.SelectionFrame(index);
        var range = _state.Ranges[index];
        if (range.VertexCount == 0) return null;
        var matrix = SvgMeshReader.ReadTransform(Node(_state.Root, index)) * SvgMeshReader.RootTransform(_state.Root);
        if (!Matrix3x2.Invert(matrix, out var inverse)) return null;
        var vertices = Mesh!.Vertices.Span.Slice(range.FirstVertex * 7, range.VertexCount * 7);
        double l = double.PositiveInfinity, t = l, r = double.NegativeInfinity, b = r;
        for (int i = 0; i < vertices.Length; i += 7)
        {
            var p = DocumentPoint(vertices, i);
            var v = Vector2.Transform(new((float)p.X, (float)p.Y), inverse);
            l = Math.Min(l, v.X); t = Math.Min(t, v.Y);
            r = Math.Max(r, v.X); b = Math.Max(b, v.Y);
        }
        return new XyvSelectionFrame(new(l, t, r, b), matrix);
    }
}