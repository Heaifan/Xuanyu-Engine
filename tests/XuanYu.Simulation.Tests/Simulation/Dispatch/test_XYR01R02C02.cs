using XuanYu.Runtime;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R02C02(ITestOutputHelper output)
{
    [Fact]
    public void AbsoluteAndRelativeEventsRespectSimulationTime()
    {
        var bus = new XyrEventBus();
        var queue = new XyrEventQueue(bus);
        var seen = new List<XyrEvent<string>>();
        using var subscription = bus.Subscribe<string>(seen.Add);
        var source = Guid.Parse("00000000-0000-0000-0000-000000000001");
        queue.AdvanceTo(10);
        queue.ScheduleAfter(5, source, "延迟");
        queue.ScheduleAt(12, null, "定时");
        queue.AdvanceTo(11);
        Assert.Empty(seen);
        Assert.Equal(0L, bus.LastSequence);
        queue.AdvanceTo(15);
        Assert.Equal(new[] { "定时", "延迟" }, seen.Select(e => e.Data));
        Assert.Equal(new long[] { 12, 15 }, seen.Select(e => e.Tick));
        Assert.Equal(new long[] { 1, 2 }, seen.Select(e => e.Sequence));
        Assert.Equal<Guid?>(source, seen[1].SourceId);
        Assert.Equal(15L, queue.CurrentTick);
        Assert.Equal(0, queue.Count);
        output.WriteLine("绝对与相对时间事件按到期 Tick 分发，事件序号在实际分发时生成。");
    }

    [Fact]
    public void EqualTicksUseOriginalReservationOrderAcrossTypes()
    {
        var bus = new XyrEventBus();
        var queue = new XyrEventQueue(bus);
        var seen = new List<string>();
        using var a = bus.Subscribe<int>(e => seen.Add($"{e.Sequence}:{e.Data}"));
        using var b = bus.Subscribe<string>(e => seen.Add($"{e.Sequence}:{e.Data}"));
        queue.ScheduleAt(20, null, 1);
        queue.ScheduleAt(20, null, "甲");
        queue.ScheduleAt(20, null, 2);
        queue.AdvanceTo(20);
        Assert.Equal(new[] { "1:1", "2:甲", "3:2" }, seen);
        output.WriteLine(string.Join(" -> ", seen));
    }

    [Fact]
    public void QueryCancelAndReschedulePreserveIdentity()
    {
        var bus = new XyrEventBus();
        var queue = new XyrEventQueue(bus);
        var seen = new List<int>();
        using var subscription = bus.Subscribe<int>(e => seen.Add(e.Data));
        var first = queue.ScheduleAt(30, null, 1);
        var second = queue.ScheduleAt(10, null, 2);
        var third = queue.ScheduleAt(5, null, 3);
        Assert.True(queue.TryGet(first, out var info));
        Assert.Equal(new XyrScheduledEvent(first, 30, null, typeof(int)), info);
        Assert.True(queue.Reschedule(first, 10));
        Assert.True(queue.TryGet(first, out info));
        Assert.Equal(10L, info.DueTick);
        Assert.True(queue.Cancel(third));
        Assert.False(queue.Cancel(third));
        Assert.False(queue.TryGet(third, out _));
        Assert.False(queue.Reschedule(third, 10));
        Assert.Equal(2, queue.Count);
        queue.AdvanceTo(30);
        Assert.Equal(new[] { 1, 2 }, seen);
        Assert.False(queue.TryGet(first, out _));
        Assert.False(queue.TryGet(second, out _));
        Assert.Equal(0, queue.Count);
        output.WriteLine("查询、取消和改期通过；改期保留原始预约编号。");
    }

    [Fact]
    public void RejectsPastTimeNegativeDelayAndNullPayload()
    {
        var bus = new XyrEventBus();
        var queue = new XyrEventQueue(bus);
        queue.AdvanceTo(10);
        Assert.Throws<ArgumentOutOfRangeException>(() => queue.ScheduleAt(9, null, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => queue.ScheduleAfter(-1, null, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => queue.AdvanceTo(9));
        Assert.Throws<ArgumentNullException>(() => queue.ScheduleAt<string>(10, null, null!));
        Assert.Equal(0, queue.Count);
        Assert.Equal(10L, queue.CurrentTick);
        Assert.Equal(1L, queue.ScheduleAfter(0, null, 1));
    }
}