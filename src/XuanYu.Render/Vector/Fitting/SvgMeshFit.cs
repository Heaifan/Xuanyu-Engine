namespace XuanYu.Render;

public readonly record struct SvgContentFit(float X, float Y, float Span);

public static class SvgMeshFit
{
    public static SvgContentFit Measure(RenderMesh mesh)
    {
        var v = mesh.Vertices.Span;
        float left = float.PositiveInfinity, top = left, right = float.NegativeInfinity, bottom = right;
        for (int i = 0; i < v.Length; i += 7)
        {
            if (v[i+6] <= 0) continue;
            left = Math.Min(left, v[i]); right = Math.Max(right, v[i]);
            top = Math.Min(top, v[i+1]); bottom = Math.Max(bottom, v[i+1]);
        }
        float span = Math.Max(right-left,bottom-top);
        return !float.IsFinite(span) || span <= 0 ? new(0,0,1) : new((left+right)/2,(top+bottom)/2,span);
    }

    public static RenderMesh ToContent(RenderMesh mesh) => Apply(mesh, Measure(mesh));

    public static RenderMesh Apply(RenderMesh mesh, SvgContentFit fit)
    {
        if (fit == new SvgContentFit(0,0,1)) return mesh;
        float[] v = mesh.Vertices.ToArray();
        for (int i = 0; i < v.Length; i += 7)
        {
            v[i] = (v[i]-fit.X)/fit.Span; v[i+1] = (v[i+1]-fit.Y)/fit.Span;
        }
        return new(mesh.AssetId, v, mesh.Indices.Span);
    }
}