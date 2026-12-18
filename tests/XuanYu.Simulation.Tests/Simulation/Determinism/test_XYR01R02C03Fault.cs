using XuanYu.Runtime;
using XuanYu.World;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R02C03Fault(ITestOutputHelper output)
{
    [Fact]
    public void FailedScheduledEventStopsFurtherTicksUntilRestart()
    {
        var session = new SimulationSession(new WorldScene(), 10);
        var mechanisms = new List<long>();
        session.RegisterMechanism("周期", 1, 0, c => mechanisms.Add(c.Tick));
        session.Start();
        var error = new InvalidOperationException("预约处理失败");
        using var sub = session.EventBus.Subscribe<int>(_ => throw error);
        session.EventQueue.ScheduleAt(1, null, 1);
        var remaining = session.EventQueue.ScheduleAt(1, null, 2);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() =>
            session.Advance(TimeSpan.FromSeconds(1))));
        Assert.Same(error, session.Fault);
        Assert.True(session.IsRunning);
        Assert.True(session.IsPaused);
        Assert.Equal(1L, session.TickCount);
        Assert.Equal(1L, session.EventQueue.CurrentTick);
        Assert.True(session.EventQueue.TryGet(remaining, out _));
        Assert.Equal(1, session.EventQueue.Count);
        Assert.Empty(mechanisms);
        Assert.Equal(0L, session.Advance(TimeSpan.FromSeconds(1)));
        Assert.Throws<InvalidOperationException>(() => session.Step());
        Assert.Throws<InvalidOperationException>(() => session.SetPaused(false));
        session.Stop();
        session.Start();
        Assert.Null(session.Fault);
        Assert.False(session.IsPaused);
        Assert.Equal(0m, session.PendingTickUnits);
        Assert.Equal(0, session.EventQueue.Count);
        session.Step();
        Assert.Equal(1L, Assert.Single(mechanisms));
        output.WriteLine("预约失败：保留未处理预约供检查；阻止继续推进，Stop/Start 恢复。");
    }

    [Fact]
    public void ImmediateEventFailureInsideMechanismFaultsSession()
    {
        var session = new SimulationSession(new WorldScene());
        var calls = new List<string>();
        session.RegisterMechanism("发布", 1, 0, c =>
            session.EventBus.Publish(c.Tick, null, "事件"));
        session.RegisterMechanism("后续", 1, 1, _ => calls.Add("后续"));
        session.Start();
        var error = new InvalidOperationException("立即处理失败");
        using var sub = session.EventBus.Subscribe<string>(_ => throw error);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => session.Step()));
        Assert.Same(error, session.Fault);
        Assert.True(session.IsPaused);
        Assert.Empty(calls);
        output.WriteLine("周期机制内立即事件失败：原异常向上传递，后续机制不执行。");
    }
}