namespace XuanYu.World.Zoc;

public enum ZocLabel : byte { Empty, First, Second, Overlap }

public readonly record struct ZocBoundaryEdge(
    ZocCell Cell, ZocCell Neighbor, ZocLabel Inside, ZocLabel Outside);

public sealed class ZocComparison
{
    public ZocMask FirstOnly { get; }
    public ZocMask SecondOnly { get; }
    public ZocMask Overlap { get; }

    private ZocComparison(ZocMask first, ZocMask second, ZocMask overlap)
    {
        FirstOnly = first;
        SecondOnly = second;
        Overlap = overlap;
    }

    public static ZocComparison Compare(ZocMask first, ZocMask second)
    {
        if (first.CellSize != second.CellSize)
            throw new ArgumentException("区域比较需要同一网格采样间距。");
        var a = first.Cells.ToHashSet();
        var b = second.Cells.ToHashSet();
        var overlap = a.ToHashSet();
        overlap.IntersectWith(b);
        a.ExceptWith(overlap);
        b.ExceptWith(overlap);
        double step = first.CellSize;
        return new(new(step, a), new(step, b), new(step, overlap));
    }

    public ZocLabel LabelAt(ZocCell cell)
    {
        if (FirstOnly.Cells.Contains(cell)) return ZocLabel.First;
        if (SecondOnly.Cells.Contains(cell)) return ZocLabel.Second;
        if (Overlap.Cells.Contains(cell)) return ZocLabel.Overlap;
        return ZocLabel.Empty;
    }

    public IEnumerable<ZocBoundaryEdge> Boundaries()
    {
        foreach (var (mask, label) in new[]
        {
            (FirstOnly, ZocLabel.First), (SecondOnly, ZocLabel.Second),
            (Overlap, ZocLabel.Overlap)
        })
            foreach (var cell in mask.Cells)
                foreach (var neighbor in cell.Neighbors())
                {
                    var other = LabelAt(neighbor);
                    // 内部相邻边只输出一次；空白边始终由非空单元输出。
                    if (other == ZocLabel.Empty || (byte)label < (byte)other)
                        yield return new(cell, neighbor, label, other);
                }
    }
}