using XuanYu.Runtime;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R02C02Dispatch(ITestOutputHelper output)
{
    [Fact]
    public void ZeroDelayRunsOnCurrentTickWhenPumped()
    {
        var bus = new XyrEventBus();
        var queue = new XyrEventQueue(bus);
        var seen = new List<XyrEvent<int>>();
        using var sub = bus.Subscribe<int>(seen.Add);
        queue.AdvanceTo(4);
        bus.Publish(4, null, 1);
        queue.ScheduleAfter(0, null, 2);
        Assert.Single(seen);
        queue.AdvanceTo(4);
        Assert.Equal(new[] { 1, 2 }, seen.Select(e => e.Data));
        Assert.All(seen, e => Assert.Equal(4L, e.Tick));
    }

    [Fact]
    public void CallbacksCanScheduleAtCurrentTickAndAfterIt()
    {
        var bus = new XyrEventBus();
        var queue = new XyrEventQueue(bus);
        var seen = new List<(int, long)>();
        using var sub = bus.Subscribe<int>(e =>
        {
            seen.Add((e.Data, e.Tick));
            Assert.Equal(e.Tick, queue.CurrentTick);
            if (e.Data != 1)
                return;
            queue.ScheduleAfter(0, null, 3);
            queue.ScheduleAfter(2, null, 4);
        });
        queue.ScheduleAt(5, null, 1);
        queue.ScheduleAt(5, null, 2);
        queue.AdvanceTo(10);
        Assert.Equal(new (int, long)[] { (1, 5), (2, 5), (3, 5), (4, 7) }, seen);
        Assert.Equal(10L, queue.CurrentTick);
        output.WriteLine("回调中的相对时间以实际到期 Tick 为基准，而不是推进目标 Tick。");
    }

    [Fact]
    public void CallbackCanCancelAnotherDueEvent()
    {
        var bus = new XyrEventBus();
        var queue = new XyrEventQueue(bus);
        var seen = new List<int>();
        queue.ScheduleAt(5, null, 1);
        var canceled = queue.ScheduleAt(5, null, 2);
        using var sub = bus.Subscribe<int>(e =>
        {
            seen.Add(e.Data);
            if (e.Data == 1)
                Assert.True(queue.Cancel(canceled));
        });
        queue.AdvanceTo(5);
        Assert.Equal(new[] { 1 }, seen);
    }

    [Fact]
    public void FailureLeavesRemainingReservationsAndActualTick()
    {
        var bus = new XyrEventBus();
        var queue = new XyrEventQueue(bus);
        var seen = new List<int>();
        using var sub = bus.Subscribe<int>(e =>
        {
            if (e.Data == 1)
                throw new InvalidOperationException("测试处理失败。");
            seen.Add(e.Data);
        });
        var failed = queue.ScheduleAt(5, null, 1);
        var remaining = queue.ScheduleAt(6, null, 2);
        Assert.Throws<InvalidOperationException>(() => queue.AdvanceTo(10));
        Assert.Equal(5L, queue.CurrentTick);
        Assert.False(queue.TryGet(failed, out _));
        Assert.True(queue.TryGet(remaining, out _));
        queue.AdvanceTo(10);
        Assert.Equal(new[] { 2 }, seen);
        Assert.Equal(10L, queue.CurrentTick);
    }

    [Fact]
    public void RecursiveAdvanceIsRejected()
    {
        var bus = new XyrEventBus();
        var queue = new XyrEventQueue(bus);
        using var sub = bus.Subscribe<int>(_ =>
            Assert.Throws<InvalidOperationException>(() => queue.AdvanceTo(10)));
        queue.ScheduleAt(5, null, 1);
        queue.AdvanceTo(6);
        Assert.Equal(6L, queue.CurrentTick);
    }
}