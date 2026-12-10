using XuanYu.World;

namespace XuanYu.Runtime;

public readonly record struct XyrTickContext(
    WorldScene World, long Tick, int PeriodTicks, int TickRate, XyrRandomStream Random)
{
    public double ElapsedSeconds => (double)Tick / TickRate;
    public double DeltaSeconds => (double)PeriodTicks / TickRate;
}