using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR01R04C03(ITestOutputHelper output)
{
    [Fact]
    public void SameSeed_DifferentPlaybackAndRestart_RepeatWholeScenario()
    {
        var scenario = CreateScenario(2);
        var fixedRun = CreateSession(scenario); var variable = CreateSession(scenario);
        var a = Observe(fixedRun); var b = Observe(variable);
        fixedRun.Start(42); fixedRun.EnableHistory(150); AdvanceTo(fixedRun, 120);
        variable.Start(42); variable.EnableHistory(150);
        Assert.Equal(30L, variable.Advance(TimeSpan.FromSeconds(1)));
        variable.SetPaused(true);
        Assert.Equal(0L, variable.Advance(TimeSpan.FromSeconds(5)));
        variable.Step(); variable.SetPaused(false); variable.SetSpeed(2m);
        Assert.Equal(60L, variable.Advance(TimeSpan.FromSeconds(1)));
        AdvanceTo(variable, 120);
        AssertCompleted(fixedRun, scenario); AssertCompleted(variable, scenario);
        Assert.Equal(108, a.Count); Assert.Equal(a.ToArray(), b.ToArray());
        var expected = Capture(fixedRun, scenario);
        EqualState(expected, Capture(variable, scenario));
        variable.Stop(); b.Clear(); variable.Start(42); variable.EnableHistory(150);
        AdvanceTo(variable, 120);
        EqualState(expected, Capture(variable, scenario)); Assert.Equal(a.ToArray(), b.ToArray());
        fixedRun.Stop(); variable.Stop();
        output.WriteLine("[XYR/综合] 两实体、三机制、120 Tick：固定步进、倍速、暂停单步、重启结果一致。");
    }

    [Fact]
    public void RestoreAndReplay_RepeatWorldQueueRandomAndMechanismTrace()
    {
        var scenario = CreateScenario(2); var session = CreateSession(scenario);
        var trace = Observe(session); session.Start(42); session.EnableHistory(150);
        AdvanceTo(session, 60); var midpoint = Capture(session, scenario);
        AdvanceTo(session, 120); var expected = Capture(session, scenario); var calls = trace.ToArray();
        AssertCompleted(session, scenario);
        session.SetPaused(true); Assert.True(session.TryRestoreHistory(60));
        EqualState(midpoint, Capture(session, scenario));
        trace.RemoveAll(item => item.Tick > 60);
        session.SetPaused(false); AdvanceTo(session, 120);
        EqualState(expected, Capture(session, scenario)); Assert.Equal(calls, trace.ToArray());
        AssertCompleted(session, scenario); session.Stop();
        output.WriteLine("[XYR/历史] 120 -> 60 -> 120：属性、事件、随机状态和执行结果完全一致。");
    }

    [Fact]
    public void PerformanceBaseline_ThousandEntities_WithoutDebugHistory()
    {
        var scenario = CreateScenario(1000); var session = CreateSession(scenario);
        session.Start(42); Assert.Null(session.OldestHistoryTick);
        long before = GC.GetAllocatedBytesForCurrentThread(); var clock = Stopwatch.StartNew();
        AdvanceTo(session, 120); clock.Stop();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        AssertCompleted(session, scenario); session.Stop();
        output.WriteLine($"[XYR/性能] 实体=1000，Tick=120，模型调用=30000，事件分发=29000，" +
            $"耗时={clock.Elapsed.TotalMilliseconds:F2} ms，分配={allocated} B，调试历史=关闭。");
    }
}