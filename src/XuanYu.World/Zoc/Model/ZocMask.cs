using System.Collections.Frozen;

namespace XuanYu.World.Zoc;

public sealed class ZocMask
{
    public double CellSize { get; }
    public IReadOnlySet<ZocCell> Cells { get; }
    public double Area => Cells.Count * CellSize * CellSize;

    internal ZocMask(double cellSize, IEnumerable<ZocCell> cells)
    {
        CellSize = cellSize;
        Cells = cells.ToFrozenSet();
    }

    public ZocStatistics Measure() => ZocMeasure.Calculate(this);
}