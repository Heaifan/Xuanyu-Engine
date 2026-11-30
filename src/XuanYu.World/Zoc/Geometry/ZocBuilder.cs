namespace XuanYu.World.Zoc;

public static class ZocBuilder
{
    public static ZocRegion Build(IReadOnlyList<ZocPoint> points, ZocProfile profile)
    {
        Validate(points, profile);
        var graph = new ZocGraph(points, profile.LinkDistance);
        var raster = new ZocRaster(profile.CellSize);
        for (int i = 0; i < points.Count; i++)
        {
            raster.Disk(points[i], profile.Radius);
            foreach (int j in graph.Links[i])
            {
                raster.Capsule(points[i], points[j], profile.Radius * 0.8);
                foreach (int k in graph.Links[j])
                    if (graph.Links[i].Contains(k))
                        raster.Triangle(points[i], points[j], points[k]);
            }
        }
        return new ZocRegion(points.Count, graph.ComponentCount,
            new ZocMask(profile.CellSize, raster.Cells));
    }

    private static void Validate(IReadOnlyList<ZocPoint> points, ZocProfile profile)
    {
        ArgumentNullException.ThrowIfNull(points);
        profile.Validate();
        foreach (var point in points)
            if (!double.IsFinite(point.X) || !double.IsFinite(point.Y))
                throw new ArgumentException("区域坐标必须为有限数值。", nameof(points));
    }
}