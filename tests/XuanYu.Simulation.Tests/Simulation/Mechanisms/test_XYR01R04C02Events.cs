using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R04C02Events
{
    private readonly record struct Counter(int Value);
    private readonly record struct Increment(int Value);
    private readonly record struct Finished(int Value);

    [Fact]
    public void PeriodicAndEventMechanisms_ShareContextAndDispatchOrder()
    {
        var source = new WorldScene(); Guid id = source.Create("实体").Id;
        source.AddComponent(id, new Counter(0));
        var session = new SimulationSession(source, 10); var order = new List<string>();
        var executions = new List<XyrMechanismExecution>(); session.MechanismExecuted += executions.Add;
        session.RegisterMechanism(new XyrMechanismDefinition("周期"), 2, 0, c =>
        {
            c.EventQueue.ScheduleAfter(0, id, new Increment(3));
            return XyrMechanismResult.Empty;
        });
        session.RegisterEventMechanism<Increment>(new("增长"), (c, e) =>
        {
            Assert.Equal(id, e.SourceId); Assert.Equal(2L, e.Tick); Assert.Equal(e.Tick, c.Tick);
            Assert.Null(c.PeriodTicks); Assert.Null(c.DeltaSeconds); Assert.Equal(0.2d, c.ElapsedSeconds);
            Assert.Same(session.RunningWorld, c.World);
            int value = c.World.GetComponent<Counter>(id).Value + e.Data.Value;
            c.World.SetComponent(id, new Counter(value)); order.Add("增长");
            c.EventBus.Publish(c.Tick, id, new Finished(value));
            return new XyrMechanismResult(new Dictionary<string, XylValue> { ["value"] = XylValue.FromNumber(value) });
        });
        session.RegisterEventMechanism<Increment>(new("观察"), (c, _) =>
        { Assert.Equal(3, c.World.GetComponent<Counter>(id).Value); order.Add("观察"); return XyrMechanismResult.Empty; });
        session.RegisterEventMechanism<Finished>(new("完成"), (_, e) =>
        { Assert.Equal(3, e.Data.Value); order.Add("完成"); return XyrMechanismResult.Empty; });
        session.Start(42); session.Step(); Assert.Empty(order); session.Step();
        Assert.Equal(new[] { "增长", "观察", "完成" }, order);
        Assert.Equal(new[] { "周期", "增长", "观察", "完成" }, executions.Select(e => e.MechanismId));
        Assert.Equal(3d, executions[1].Result.Outputs["value"].AsNumber());
        Assert.Equal(0, source.GetComponent<Counter>(id).Value);
    }

    [Fact]
    public void EventRegistrations_PersistAcrossRunsWithoutDuplicateSubscriptions()
    {
        var session = new SimulationSession(new WorldScene()); var draws = new List<ulong>();
        session.RegisterEventMechanism<int>(new("事件"), (c, _) =>
        { draws.Add(c.Random.NextUInt64()); return XyrMechanismResult.Empty; });
        Assert.Throws<ArgumentException>(() => session.RegisterEventMechanism<string>(new("事件"), (_, _) => XyrMechanismResult.Empty));
        session.Start(42); var oldBus = session.EventBus;
        Assert.Throws<InvalidOperationException>(() => session.RegisterEventMechanism<int>(new("新"), (_, _) => XyrMechanismResult.Empty));
        session.EventQueue.ScheduleAt(1, null, 1); session.Step(); session.Stop();
        oldBus.Publish(1, null, 1); Assert.Single(draws);
        session.Start(42); session.EventQueue.ScheduleAt(1, null, 1); session.Step();
        ulong expected = new XyrRandomService(42).GetStream("event/事件").NextUInt64();
        Assert.Equal(new[] { expected, expected }, draws);
    }

    [Fact]
    public void ScheduledEventFailure_UsesExistingFaultPolicy()
    {
        var session = new SimulationSession(new WorldScene()); var failure = new InvalidOperationException("故障");
        session.RegisterEventMechanism<int>(new("失败"), (_, _) => throw failure);
        session.Start(0); session.EventQueue.ScheduleAt(1, null, 1);
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => session.Step()));
        Assert.Same(failure, session.Fault); Assert.True(session.IsPaused);
    }
}