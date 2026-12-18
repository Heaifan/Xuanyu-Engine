using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR01R04C03
{
    private readonly record struct Trace(long Tick, string Id, double Value);
    private sealed record Snapshot(long Tick, long Sequence,
        (Guid Id, double Amount, int Deliveries)[] Fields,
        KeyValuePair<string, ulong>[] Random,
        (XyrScheduledEvent Info, string Payload)[] Pending,
        XyrScheduledEvent[] Dispatched);

    private static List<Trace> Observe(SimulationSession session)
    {
        var trace = new List<Trace>();
        session.MechanismExecuted += value => trace.Add(new(value.Tick, value.MechanismId,
            value.Result.Outputs["value"].AsNumber()));
        return trace;
    }

    private static Snapshot Capture(SimulationSession session, Scenario scenario)
    {
        var world = session.RunningWorld!; var queue = session.EventQueue;
        return new(session.TickCount, session.EventBus.LastSequence,
            scenario.Entities.Select(id => (id, world.GetXysValue<double>(id, Component, AmountField),
                world.GetXysValue<int>(id, Component, CountField))).ToArray(),
            session.Random.CaptureState().Streams.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToArray(),
            queue.GetScheduledEvents().Select(info =>
            {
                Assert.True(queue.TryDescribePayload(info.Id, out string payload));
                return (info, payload);
            }).ToArray(), queue.GetDispatchedEvents());
    }

    private static void EqualState(Snapshot expected, Snapshot actual)
    {
        Assert.Equal(expected.Tick, actual.Tick); Assert.Equal(expected.Sequence, actual.Sequence);
        Assert.Equal(expected.Fields, actual.Fields); Assert.Equal(expected.Random, actual.Random);
        Assert.Equal(expected.Pending, actual.Pending); Assert.Equal(expected.Dispatched, actual.Dispatched);
    }

    private static void AssertCompleted(SimulationSession session, Scenario scenario)
    {
        Assert.Equal(120L, session.TickCount);
        Assert.Equal(29L * scenario.Entities.Length, session.EventBus.LastSequence);
        var pending = session.EventQueue.GetScheduledEvents();
        Assert.Equal(scenario.Entities.Length, pending.Length);
        Assert.All(pending, item => Assert.Equal(123L, item.DueTick));
        var world = session.RunningWorld!;
        foreach (Guid id in scenario.Entities)
        {
            Assert.Equal(29, world.GetXysValue<int>(id, Component, CountField));
            Assert.InRange(world.GetXysValue<double>(id, Component, AmountField), 138d, 254d);
            Assert.Equal(10d, scenario.Source.GetXysValue<double>(id, Component, AmountField));
            Assert.Equal(0, scenario.Source.GetXysValue<int>(id, Component, CountField));
        }
    }

    private static void AdvanceTo(SimulationSession session, long target)
    {
        while (session.TickCount < target) session.Step();
    }
}