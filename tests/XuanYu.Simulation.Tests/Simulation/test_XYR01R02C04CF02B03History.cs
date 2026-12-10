using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R02C04CF02B03History
{
    private readonly record struct Counter(int Value);

    [Fact]
    public void Restore_ReinstatesWorldQueueSequenceAndRepeatsActualMechanisms()
    {
        var source = new WorldScene(); var id = source.Create("实体").Id;
        source.AddComponent(id, new Counter(0));
        var session = new SimulationSession(source);
        session.RegisterMechanism("周期", 2, 0, c =>
        {
            c.World.SetComponent(id, new Counter(c.World.GetComponent<Counter>(id).Value + 1));
            session.EventQueue.ScheduleAfter(1, id, 10);
        });
        session.Start(); session.EnableHistory(20);
        var world = session.RunningWorld!; var queue = session.EventQueue;
        var trace = new List<(long Tick, long Sequence, int Data)>();
        using var sub = session.EventBus.Subscribe<int>(e =>
        {
            trace.Add((e.Tick, e.Sequence, e.Data));
            world.SetComponent(id, new Counter(world.GetComponent<Counter>(id).Value + e.Data));
        });
        long first = queue.ScheduleAt(2, id, 3);
        for (int i = 0; i < 5; i++) session.Step();
        Assert.Equal(25, world.GetComponent<Counter>(id).Value);
        var expected = trace.ToArray(); long revision = queue.Revision;
        session.SetPaused(true);
        Assert.True(session.TryRestoreHistory(1));
        Assert.Same(world, session.RunningWorld); Assert.Same(queue, session.EventQueue);
        Assert.Equal(1L, session.TickCount); Assert.Equal(1L, queue.CurrentTick);
        Assert.Equal(0L, session.EventBus.LastSequence); Assert.True(queue.Revision > revision);
        Assert.Equal(0, world.GetComponent<Counter>(id).Value);
        Assert.Equal(first, Assert.Single(queue.GetScheduledEvents()).Id);
        Assert.Empty(queue.GetDispatchedEvents()); Assert.Equal(0m, session.PendingTickUnits);
        trace.Clear(); session.SetPaused(false);
        for (int i = 0; i < 4; i++) session.Step();
        Assert.Equal(expected, trace.ToArray()); Assert.Equal(25, world.GetComponent<Counter>(id).Value);
        Assert.Equal(0, source.GetComponent<Counter>(id).Value);
        Assert.Equal(new long[] { 1, 2, 3 }, queue.GetDispatchedEvents().Select(e => e.Id));
        Assert.Equal(4L, queue.ScheduleAfter(1, id, 1));
    }

    [Fact]
    public void RestoreReinstatesCancelledAndRescheduledEvents()
    {
        var session = new SimulationSession(new WorldScene());
        long cancelled = 0, moved = 0;
        session.RegisterMechanism("改期", 2, 0, c =>
        {
            if (c.Tick != 2) return;
            session.EventQueue.Cancel(cancelled);
            session.EventQueue.Reschedule(moved, 90);
        });
        session.Start(); session.EnableHistory(10);
        var queue = session.EventQueue;
        cancelled = queue.ScheduleAt(5, null, "取消"); moved = queue.ScheduleAt(6, null, "改期");
        session.Step(); session.Step();
        Assert.Equal(90L, Assert.Single(queue.GetScheduledEvents()).DueTick);
        session.SetPaused(true); Assert.True(session.TryRestoreHistory(1));
        Assert.Equal(new long[] { 5, 6 }, queue.GetScheduledEvents().Select(e => e.DueTick));
        session.Step(); Assert.Equal(90L, Assert.Single(queue.GetScheduledEvents()).DueTick);
        Assert.False(queue.TryGet(cancelled, out _));
    }

    [Fact]
    public void HistoryIsBounded_AndSubscriptionChangesInvalidateOldFrames()
    {
        var session = new SimulationSession(new WorldScene());
        session.Start(); session.EnableHistory(3);
        for (int i = 0; i < 5; i++) session.Step();
        Assert.Equal(2L, session.OldestHistoryTick);
        session.SetPaused(true);
        Assert.False(session.TryRestoreHistory(1));
        using var subscription = session.EventBus.Subscribe<int>(_ => { });
        Assert.Null(session.OldestHistoryTick); Assert.False(session.TryRestoreHistory(4));
        session.Step(); Assert.Equal(5L, session.OldestHistoryTick);
        Assert.True(session.TryRestoreHistory(5));
        session.Stop(); Assert.Null(session.OldestHistoryTick);
        session.Start(); Assert.Null(session.OldestHistoryTick);
    }
}