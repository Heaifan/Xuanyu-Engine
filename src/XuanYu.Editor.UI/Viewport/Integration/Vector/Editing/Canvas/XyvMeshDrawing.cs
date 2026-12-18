using Avalonia;
using Avalonia.Media;
using XuanYu.Render;

namespace XuanYu.Editor.UI;

internal sealed class XyvMeshDrawing
{
    private readonly List<(StreamGeometry Geometry, IBrush Brush)> _batches = [];
    public Rect Bounds { get; }

    public XyvMeshDrawing(RenderMesh mesh)
    {
        var vertices = mesh.Vertices.Span;
        double left = double.PositiveInfinity, top = left, right = double.NegativeInfinity, bottom = right;
        for (int i = 0; i < vertices.Length; i += 7)
        {
            left = Math.Min(left, vertices[i]); right = Math.Max(right, vertices[i]);
            top = Math.Min(top, vertices[i + 1]); bottom = Math.Max(bottom, vertices[i + 1]);
        }
        Bounds = new Rect(left, top, right - left, bottom - top);
        for (int start = 0; start < vertices.Length;)
        {
            Color color = Paint(vertices, start);
            int end = start + 21;
            // 半透明图元不能按颜色跨图元合批，否则会改变叠加效果。
            while (vertices[start + 6] == 1f && end < vertices.Length &&
                vertices[end + 6] == 1f && Paint(vertices, end) == color) end += 21;
            var geometry = new StreamGeometry();
            using (var g = geometry.Open())
            {
                g.SetFillRule(FillRule.NonZero);
                for (int i = start; i < end; i += 21) AddTriangle(g, vertices, i);
            }
            _batches.Add((geometry, new SolidColorBrush(color)));
            start = end;
        }
    }

    public void Draw(DrawingContext context, Point center, double extent)
    {
        using var transform = context.PushTransform(new Matrix(extent, 0, 0, extent, center.X, center.Y));
        foreach (var (geometry, brush) in _batches) context.DrawGeometry(brush, null, geometry);
    }

    private static void AddTriangle(StreamGeometryContext g, ReadOnlySpan<float> v, int i)
    {
        Point a = new(v[i], v[i + 1]), b = new(v[i + 7], v[i + 8]), c = new(v[i + 14], v[i + 15]);
        // 同一填充的三角形必须保持同向绕序，内部公共边才能消除。
        if ((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X) < 0) (b, c) = (c, b);
        g.BeginFigure(a, true); g.LineTo(b); g.LineTo(c); g.EndFigure(true);
    }

    private static Color Paint(ReadOnlySpan<float> v, int i) =>
        Color.FromArgb(Channel(v[i + 6]), Channel(v[i + 3]), Channel(v[i + 4]), Channel(v[i + 5]));

    private static byte Channel(float value) => (byte)Math.Round(Math.Clamp(value, 0f, 1f) * 255);
}