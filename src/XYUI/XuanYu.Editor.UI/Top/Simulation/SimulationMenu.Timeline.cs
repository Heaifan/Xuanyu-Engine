namespace XuanYu.Editor.UI.Top.Simulation;

internal sealed partial class SimulationMenu
{
    private const int SeekBatchTicks = 30;
    private long? _seekTarget;
    internal long? SeekTarget => _seekTarget;
    internal Func<long>? TimelineCursor { get; set; }

    internal void PauseForTimelineSeek()
    {
        var session = _wb.Simulation;
        if (!session.IsRunning || session.IsPaused) return;
        if (_seekTarget is null) FlushFrame();
        else _seekTarget = null;
        _wb.SetSimulationPaused(true);
        _clock.Restart();
    }

    private void ResumeFromTimeline()
    {
        var session = _wb.Simulation;
        long target = TimelineCursor?.Invoke() ?? session.TickCount;
        if (session.Fault is not null)
        { _wb.Log.Write("[XYR/时间轴] 模拟故障，请停止后重新开始。"); return; }
        if (target < session.TickCount && !_wb.TryRestoreSimulationTick(target)) return;
        _seekTarget = target > session.TickCount ? target : null;
        if (_seekTarget is long tick) LogSeek(tick);
        _clock.Restart();
        _wb.SetSimulationPaused(false);
    }

    private void LogSeek(long target) => _wb.Log.Write(
        $"[XYR/时间轴] 开始真实推进：Tick {_wb.Simulation.TickCount} -> {target}");

    private void FlushSeekFrame(long target)
    {
        var session = _wb.Simulation;
        try { _wb.AdvanceSimulationToward(target, SeekBatchTicks); }
        catch (Exception error) when (session.Fault is not null)
        {
            _seekTarget = null;
            _wb.Log.Error($"[XYR/时间轴] 推进失败：{error.Message}", "XYR");
            _wb.SetSimulationPaused(true);
            _clock.Restart();
            FrameAdvanced?.Invoke();
            return;
        }
        if (session.TickCount == target)
        {
            _seekTarget = null;
            _wb.Log.Write($"[XYR/时间轴] 已到目标 Tick {target}，继续正常播放");
        }
        _clock.Restart();
        FrameAdvanced?.Invoke();
    }
}