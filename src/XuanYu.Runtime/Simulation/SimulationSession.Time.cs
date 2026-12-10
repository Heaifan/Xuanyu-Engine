namespace XuanYu.Runtime;

public sealed partial class SimulationSession
{
    private decimal _pendingTickUnits;
    public bool IsPaused { get; private set; }
    public decimal Speed { get; private set; } = 1m;
    public decimal PendingTickUnits => _pendingTickUnits;

    public void SetPaused(bool paused)
    {
        RequireWorld();
        if (!paused) RequireHealthyRun();
        IsPaused = paused;
    }

    public void SetSpeed(decimal speed)
    {
        RequireWorld();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(speed);
        Speed = speed;
    }

    public long Advance(TimeSpan elapsed)
    {
        var world = RequireWorld();
        ArgumentOutOfRangeException.ThrowIfLessThan(elapsed, TimeSpan.Zero);
        if (IsPaused) return 0;

        // 单个模拟 Tick 对应 TimeSpan.TicksPerSecond 个累计单位。
        _pendingTickUnits += (decimal)elapsed.Ticks * TickRate * Speed;
        long before = TickCount;
        while (_pendingTickUnits >= TimeSpan.TicksPerSecond)
        {
            _pendingTickUnits -= TimeSpan.TicksPerSecond;
            ExecuteTick(world);
        }
        return TickCount - before;
    }
}