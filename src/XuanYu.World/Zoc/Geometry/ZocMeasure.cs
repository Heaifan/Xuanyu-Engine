namespace XuanYu.World.Zoc;

public readonly record struct ZocStatistics(
    double Area, double Perimeter, double ExtentX, double ExtentY, int MaskComponents)
{
    public double EquivalentRadius => Math.Sqrt(Area / Math.PI);
}

internal static class ZocMeasure
{
    public static ZocStatistics Calculate(ZocMask mask)
    {
        if (mask.Cells.Count == 0) return default;
        long minX = long.MaxValue, minY = long.MaxValue;
        long maxX = long.MinValue, maxY = long.MinValue;
        long edges = 0;
        foreach (var cell in mask.Cells)
        {
            minX = Math.Min(minX, cell.X); maxX = Math.Max(maxX, cell.X);
            minY = Math.Min(minY, cell.Y); maxY = Math.Max(maxY, cell.Y);
            foreach (var neighbor in cell.Neighbors())
                if (!mask.Cells.Contains(neighbor)) edges++;
        }
        double step = mask.CellSize;
        return new(mask.Area, edges * step,
            ((double)maxX - minX + 1) * step, ((double)maxY - minY + 1) * step,
            CountComponents(mask.Cells));
    }

    private static int CountComponents(IReadOnlySet<ZocCell> cells)
    {
        var remaining = cells.ToHashSet();
        var queue = new Queue<ZocCell>();
        int count = 0;
        while (remaining.Count != 0)
        {
            var start = remaining.First();
            remaining.Remove(start);
            queue.Enqueue(start);
            count++;
            while (queue.TryDequeue(out var cell))
                foreach (var neighbor in cell.Neighbors())
                    if (remaining.Remove(neighbor)) queue.Enqueue(neighbor);
        }
        return count;
    }
}