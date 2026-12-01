using System.Numerics;
using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

internal sealed class ZocCellOutline(ZocComparison comparison)
{
    private readonly Dictionary<ZocCell, ZocContourVertex> _samples = [];

    public IEnumerable<ZocCell> Patches()
    {
        var patches = new HashSet<ZocCell>();
        foreach (var mask in new[] { comparison.FirstOnly, comparison.SecondOnly, comparison.Overlap })
            foreach (var cell in mask.Cells)
            {
                patches.Add(cell);
                patches.Add(new(cell.X - 1, cell.Y));
                patches.Add(new(cell.X, cell.Y - 1));
                patches.Add(new(cell.X - 1, cell.Y - 1));
            }
        return patches;
    }

    public ZocContourVertex At(long x, long y)
    {
        var cell = new ZocCell(x, y);
        if (_samples.TryGetValue(cell, out var sample)) return sample;
        Vector4 weights = default;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int label = (int)comparison.LabelAt(new(x + dx, y + dy));
                // 中心权重大于邻居总和，保留每个原始单元中心的归属。
                float weight = dx == 0 && dy == 0 ? 12f : 1f;
                weights += label switch
                {
                    0 => new Vector4(weight, 0, 0, 0),
                    1 => new Vector4(0, weight, 0, 0),
                    2 => new Vector4(0, 0, weight, 0),
                    _ => new Vector4(0, 0, 0, weight)
                };
            }
        sample = new(x + .5, y + .5, weights / 20f);
        _samples.Add(cell, sample);
        return sample;
    }
}