namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    public const int RuntimeFrameRate = 30;

    // 保留固定步进调用，实际编辑器定时器走 AdvanceSimulationFrame。
    public void AdvanceSimulationTick()
    {
        long before = Simulation.TickCount;
        if (!Simulation.IsPaused) Simulation.Step();
        TickRuntimeCamera(1d / RuntimeFrameRate);
        RefreshSimulationSecond(before);
    }

    public void AdvanceSimulationFrame(TimeSpan elapsed)
    {
        long before = Simulation.TickCount;
        Simulation.Advance(elapsed);
        TickRuntimeCamera(elapsed.TotalSeconds);
        RefreshSimulationSecond(before);
    }

    public long AdvanceSimulationToward(long target, int maxTicks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxTicks);
        if (!Simulation.IsRunning || Simulation.IsPaused) return 0;
        long before = Simulation.TickCount;
        int count = (int)Math.Min(maxTicks, Math.Max(0L, target - before));
        for (int i = 0; i < count; i++) Simulation.Step();
        if (count > 0 && Simulation.TickCount == target) Changed?.Invoke();
        else RefreshSimulationSecond(before);
        return Simulation.TickCount - before;
    }

    public void SetSimulationPaused(bool paused)
    {
        Simulation.SetPaused(paused);
        Log.Write(paused ? "[XYR] 模拟暂停" : "[XYR] 模拟恢复");
        Changed?.Invoke();
    }

    public void SetSimulationSpeed(decimal speed)
    {
        Simulation.SetSpeed(speed);
        Log.Write($"[XYR] 模拟倍速：{speed}×");
        Changed?.Invoke();
    }

    public void StepSimulationOnce()
    {
        if (!Simulation.IsPaused)
            throw new InvalidOperationException("请先暂停模拟。");
        Simulation.Step();
        Log.Write($"[XYR] 单步：Tick {Simulation.TickCount}");
        Changed?.Invoke();
    }

    private void RefreshSimulationSecond(long before)
    {
        if (before / Simulation.TickRate != Simulation.TickCount / Simulation.TickRate)
            Changed?.Invoke();
    }
}