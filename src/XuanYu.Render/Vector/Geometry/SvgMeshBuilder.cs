using System.Numerics;

namespace XuanYu.Render;

internal sealed partial class SvgMeshBuilder(Vector2 center, float extent)
{
    private readonly List<float> _vertices = [];
    public int VertexCount => _vertices.Count / 7;
    public Matrix3x2 Transform { get; set; } = Matrix3x2.Identity;
    public float Opacity { get; set; } = 1;

    public RenderMesh Build(string id) => _vertices.Count > 0
        ? new RenderMesh(id, _vertices.ToArray())
        : throw new InvalidDataException("SVG 没有可绘制的图元。");

    public SvgGradient? Gradient { get; set; }

    private void Triangle(Vector2 a, Vector2 b, Vector2 c, Vector3 color)
    {
        if (Gradient is { } gradient) { Shade(a, b, c, gradient, 0); return; }
        SolidTriangle(a, b, c, color, Opacity);
    }

    private void SolidTriangle(Vector2 a, Vector2 b, Vector2 c, Vector3 color, float opacity)
    {
        Add(a); Add(b); Add(c);
        void Add(Vector2 p)
        {
            var v = (Vector2.Transform(p, Transform)-center)/extent;
            _vertices.AddRange([v.X,v.Y,0,color.X,color.Y,color.Z,opacity]);
        }
    }

    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector3 color)
    {
        Triangle(a,b,c,color); Triangle(a,c,d,color);
    }
}

internal static class SvgPoints
{
    public static IEnumerable<Vector2> DistinctAdjacent(this IEnumerable<Vector2> points)
    {
        Vector2? previous = null;
        foreach (var point in points)
        {
            if (point == previous) continue;
            previous=point;
            yield return point;
        }
    }
}