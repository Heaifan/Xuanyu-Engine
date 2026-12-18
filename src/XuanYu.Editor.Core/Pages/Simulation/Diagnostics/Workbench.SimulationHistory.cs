namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    public bool TryRestoreSimulationTick(long tick)
    {
        long before = Simulation.TickCount;
        if (!Simulation.TryRestoreHistory(tick))
        {
            string range = Simulation.OldestHistoryTick is long oldest ? $"Tick {oldest}–{before}" : "无可用历史";
            Log.Write($"[XYR/时间轴] 目标 Tick {tick} 不可恢复（{range}），保持暂停。");
            return false;
        }
        SelectRuntimeEntity(RuntimeSelectedId);
        Log.Write($"[XYR/时间轴] 已恢复历史世界、事件队列、序号及随机状态：Tick {before} -> {tick}");
        Changed?.Invoke();
        return true;
    }
}