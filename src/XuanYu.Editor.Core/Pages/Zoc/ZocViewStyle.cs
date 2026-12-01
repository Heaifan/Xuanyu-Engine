using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

public readonly record struct ZocViewStyle(bool Fill, bool Outline, bool Overlap,
    bool Contact, bool WaterSurface, float Opacity)
{
    public static ZocViewStyle Default => new(true, true, true, true, false, 0.22f);
}

public sealed record ZocViewSnapshot(GeoZocFrame Frame, Guid? FirstRoot, Guid? SecondRoot,
    ZocRegion First, ZocRegion Second, ZocComparison Comparison, ZocStatistics FirstStats,
    ZocStatistics SecondStats, bool SharedParticipants, int ExcludedCount);