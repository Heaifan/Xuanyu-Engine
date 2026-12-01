using System.Numerics;
using XuanYu.Render;
using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

public static class ZocSurfaceMesh
{
    public static RenderMesh? Build(ZocComparison comparison, ZocViewStyle style, int selectedSlot,
        Func<double, double, Vector3?> project)
    {
        var mesh = new ZocMeshPatch(project);
        var contour = new ZocCellOutline(comparison);
        double step = comparison.FirstOnly.CellSize;
        const int side = ZocContourInterpolation.Side;
        Span<ZocContourVertex> samples = stackalloc ZocContourVertex[side * side];
        foreach (var cell in contour.Patches())
        {
            var a = contour.At(cell.X, cell.Y); var b = contour.At(cell.X + 1, cell.Y);
            var c = contour.At(cell.X + 1, cell.Y + 1); var d = contour.At(cell.X, cell.Y + 1);
            if (TryUniform(mesh, a, b, c, d, step, style)) continue;
            ZocContourInterpolation.SamplePatch(contour, cell, samples);
            for (int y = 0; y < side - 1; y++)
                for (int x = 0; x < side - 1; x++)
                {
                    int i = y * side + x;
                    AddPatch(mesh, samples[i], samples[i + 1], samples[i + side + 1],
                        samples[i + side], step, style, selectedSlot);
                }
        }
        return mesh.Finish();
    }

    private static bool TryUniform(ZocMeshPatch mesh, ZocContourVertex a, ZocContourVertex b,
        ZocContourVertex c, ZocContourVertex d, double step, ZocViewStyle style)
    {
        int label = a.Winner;
        if (b.Winner != label || c.Winner != label || d.Winner != label) return false;
        if (Filled(style, label) && Point(mesh, a, step) is { } av && Point(mesh, b, step) is { } bv &&
            Point(mesh, c, step) is { } cv && Point(mesh, d, step) is { } dv)
            mesh.Quad(av, bv, cv, dv, Color(label, style.Opacity));
        return true;
    }

    private static void AddPatch(ZocMeshPatch mesh, ZocContourVertex a, ZocContourVertex b,
        ZocContourVertex c, ZocContourVertex d, double step, ZocViewStyle style, int selected)
    {
        if (TryUniform(mesh, a, b, c, d, step, style)) return;
        var center = a.Mix(c, .5).Mix(b.Mix(d, .5), .5);
        AddTriangle(mesh, a, b, center, step, style, selected);
        AddTriangle(mesh, b, c, center, step, style, selected);
        AddTriangle(mesh, c, d, center, step, style, selected);
        AddTriangle(mesh, d, a, center, step, style, selected);
    }

    private static void AddTriangle(ZocMeshPatch mesh, ZocContourVertex a, ZocContourVertex b,
        ZocContourVertex c, double step, ZocViewStyle style, int selected)
    {
        for (int label = 1; label < 4; label++)
        {
            var polygon = ZocContourPolygon.Clip(a, b, c, label);
            if (polygon.Count < 3) continue;
            var middle = new ZocContourVertex(polygon.Average(p => p.X),
                polygon.Average(p => p.Y), default);
            if (Point(mesh, middle, step) is not { } center) continue;
            bool fill = Filled(style, label);
            var color = Color(label, style.Opacity);
            for (int i = 0; i < polygon.Count; i++)
            {
                var p = polygon[i]; var q = polygon[(i + 1) % polygon.Count];
                if (p.X == q.X && p.Y == q.Y) continue;
                int neighbor = (int)ZocContourPolygon.Neighbor(p, q, label);
                bool border = neighbor == 0 ? style.Outline : neighbor != label && style.Contact;
                if (!fill && !border) continue;
                if (Point(mesh, p, step) is not { } pv || Point(mesh, q, step) is not { } qv) continue;
                if (!border) { mesh.Triangle(center, pv, qv, color, color); continue; }
                var innerP = p.Mix(middle, .50); var innerQ = q.Mix(middle, .50);
                if (Point(mesh, innerP, step) is not { } ip || Point(mesh, innerQ, step) is not { } iq) continue;
                var edge = selected != 0 && (label == selected || label == 3)
                    ? new Vector4(1f, .72f, .19f, .97f) : Color(label, .92f);
                if (fill) mesh.Triangle(center, ip, iq, color, color);
                mesh.Quad(ip, pv, qv, iq, edge);
            }
        }
    }

    private static Vector3? Point(ZocMeshPatch mesh, ZocContourVertex point, double step) =>
        mesh.Point(point.X * step, point.Y * step);

    private static bool Filled(ZocViewStyle style, int label) =>
        label != 0 && style.Fill && style.Opacity > 0 && (label != 3 || style.Overlap);

    private static Vector4 Color(int label, float alpha) => label switch
    {
        1 => new(.14f, .41f, .61f, alpha),
        2 => new(.72f, .29f, .31f, alpha),
        _ => new(.72f, .55f, .24f, alpha)
    };
}