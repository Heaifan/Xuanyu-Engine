namespace XuanYu.Render;

public static class BillboardMeshReuse
{
    public static RenderMesh? Find(RenderDraw draw, IReadOnlySet<RenderMesh> active,
        IEnumerable<RenderMesh> candidates)
    {
        if (!draw.IsBillboard || !draw.DemUV.IsEmpty ||
            !draw.Mesh.AssetId.StartsWith("asset/", StringComparison.Ordinal)) return null;
        var next = draw.Mesh;
        foreach (var previous in candidates)
        {
            if (active.Contains(previous) || previous.AssetId != next.AssetId ||
                previous.VertexCount != next.VertexCount) continue;
            if (previous.Indices.Span.SequenceEqual(next.Indices.Span)) return previous;
        }
        return null;
    }
}