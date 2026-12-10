using XuanYu.Runtime;
using XuanYu.World;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R02C03(ITestOutputHelper output)
{
    [Fact]
    public void RestartCreatesIndependentEventEnvironment()
    {
        var session = new SimulationSession(new WorldScene());
        Assert.Throws<InvalidOperationException>(() => { _ = session.EventBus; });
        Assert.Throws<InvalidOperationException>(() => { _ = session.EventQueue; });
        session.Start();
        var oldBus = session.EventBus;
        var oldQueue = session.EventQueue;
        var oldCalls = new List<int>();
        using var oldSubscription = oldBus.Subscribe<int>(e => oldCalls.Add(e.Data));
        oldBus.Publish(0, null, 1);
        oldQueue.ScheduleAfter(10, null, 99);
        session.Stop();
        Assert.Throws<InvalidOperationException>(() => { _ = session.EventBus; });
        Assert.Throws<InvalidOperationException>(() => { _ = session.EventQueue; });
        session.Start();
        Assert.NotSame(oldBus, session.EventBus);
        Assert.NotSame(oldQueue, session.EventQueue);
        Assert.Equal(0L, session.EventBus.LastSequence);
        Assert.Equal(0L, session.EventQueue.CurrentTick);
        Assert.Equal(0, session.EventQueue.Count);
        var calls = new List<XyrEvent<int>>();
        using var subscription = session.EventBus.Subscribe<int>(calls.Add);
        Assert.Equal(1L, session.EventQueue.ScheduleAfter(1, null, 2));
        for (int i = 0; i < 10; i++) session.Step();
        Assert.Equal(1, Assert.Single(oldCalls));
        var received = Assert.Single(calls);
        Assert.Equal(2, received.Data);
        Assert.Equal(1L, received.Sequence);
        Assert.Equal(1L, received.Tick);
        output.WriteLine("Play/Stop/Play：事件总线、订阅、预约及序号独立重建。");
    }

    [Fact]
    public void TickPhasesKeepSessionAndQueueAligned()
    {
        var session = new SimulationSession(new WorldScene());
        var trace = new List<string>();
        session.RegisterMechanism("周期机制", 1, 0, c =>
        {
            trace.Add($"机制:{c.Tick}:{session.EventQueue.CurrentTick}");
            if (c.Tick != 1) return;
            session.EventBus.Publish(c.Tick, null, "立即");
            session.EventQueue.ScheduleAfter(0, null, "零延迟");
            session.EventQueue.ScheduleAfter(1, null, "下一拍");
        });
        session.Start();
        using var sub = session.EventBus.Subscribe<string>(e =>
            trace.Add($"{e.Data}:{e.Tick}:{session.TickCount}:{session.EventQueue.CurrentTick}"));
        session.EventQueue.ScheduleAt(0, null, "初始");
        session.EventQueue.ScheduleAt(1, null, "到期");
        session.Step();
        session.EventQueue.ScheduleAfter(0, null, "边界");
        session.Step();
        Assert.Equal(new[]
        {
            "初始:0:0:0", "到期:1:1:1", "机制:1:1", "立即:1:1:1",
            "零延迟:1:1:1", "边界:1:1:1", "下一拍:2:2:2", "机制:2:2"
        }, trace);
        Assert.Equal(6L, session.EventBus.LastSequence);
        Assert.Equal(2L, session.EventQueue.CurrentTick);
        Assert.Equal(0, session.EventQueue.Count);
        output.WriteLine(string.Join(" -> ", trace));
    }
}