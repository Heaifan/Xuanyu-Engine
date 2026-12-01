using System.Numerics;
using XuanYu.Render;

namespace XuanYu.Editor.Pages;

internal sealed class ZocMeshPatch(Func<double, double, Vector3?> project)
{
    private readonly Dictionary<(double X, double Y), Vector3?> _points = [];
    private readonly List<float> _vertices = [];
    private readonly List<uint> _indices = [];

    public Vector3? Point(double x, double y)
    {
        var key = (x, y);
        if (!_points.TryGetValue(key, out var value)) _points[key] = value = project(x, y);
        return value;
    }

    private uint Vertex(Vector3 point, Vector4 color)
    {
        uint index = (uint)(_vertices.Count / 7);
        _vertices.AddRange([point.X, point.Y, point.Z, color.X, color.Y, color.Z, color.W]);
        return index;
    }

    public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector4 center, Vector4 edge)
    {
        _indices.Add(Vertex(a, center));
        _indices.Add(Vertex(b, edge));
        _indices.Add(Vertex(c, edge));
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 color)
    {
        uint start = Vertex(a, color);
        Vertex(b, color); Vertex(c, color); Vertex(d, color);
        _indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
    }

    public RenderMesh? Finish() => _indices.Count == 0 ? null :
        new RenderMesh("zoc/surface", _vertices.ToArray(), _indices.ToArray());
}