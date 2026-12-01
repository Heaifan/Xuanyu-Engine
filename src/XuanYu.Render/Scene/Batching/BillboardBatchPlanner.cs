namespace XuanYu.Render;

public readonly record struct BillboardBatch(int First, int Count, bool Instanced);

public static class BillboardBatchPlanner
{
    public static RenderDraw[] Sort(IReadOnlyList<RenderDraw> draws) => draws
        .Where(d => d.Visible && d.IsBillboard && !d.IsSurfaceOverlay)
        .OrderByDescending(d => d.ModelToClip.M43 / d.ModelToClip.M44).ToArray();

    public static IEnumerable<BillboardBatch> Plan(RenderDraw[] sorted, bool enabled)
    {
        for (int i = 0; i < sorted.Length;)
        {
            int end = i + 1;
            if (enabled && Eligible(sorted[i]))
                while (end < sorted.Length && Eligible(sorted[end]) &&
                    ReferenceEquals(sorted[i].Mesh, sorted[end].Mesh)) end++;
            yield return new(i, end - i, end - i > 1);
            i = end;
        }
    }

    private static bool Eligible(RenderDraw d) => d.Mesh.TerrainElevations.IsEmpty &&
        d.Mesh.TerrainShadedColors.IsEmpty && d.ResidentDem is null && d.WaterAtlas is null &&
        d.DemUV.IsEmpty && d.ContourLabelGaps.IsEmpty && d.ContourLabelGap == default &&
        d.ContourIntervalMeters == 0 && d.ContourNextIntervalMeters == 0 && d.ContourOpacity == 0;
}