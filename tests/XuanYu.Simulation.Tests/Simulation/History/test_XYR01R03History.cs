using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R03History
{
    private readonly record struct Counter(int Value);

    [Fact]
    public void Rewind_ReplaysMechanismAndEventRandomnessWithWorldAndQueue()
    {
        var source = new WorldScene(); var id = source.Create("实体").Id;
        source.AddComponent(id, new Counter(0));
        var session = new SimulationSession(source);
        var trace = new List<(long Tick, ulong Value)>();
        session.RegisterMechanism("机制", 1, 0, c =>
        {
            ulong value = c.Random.NextUInt64(); trace.Add((c.Tick, value));
            session.EventQueue.ScheduleAfter(1, id, 1);
        });
        session.Start(20261210); session.EnableHistory(20);
        var world = session.RunningWorld!; var service = session.Random;
        var eventRandom = service.GetStream("event/计数");
        using var sub = session.EventBus.Subscribe<int>(e =>
        {
            int value = eventRandom.NextInt32(1, 100);
            trace.Add((e.Tick, (ulong)value));
            world.SetComponent(id, new Counter(world.GetComponent<Counter>(id).Value + value));
        });
        for (int i = 0; i < 5; i++) session.Step();
        var expected = trace.ToArray(); int expectedCount = world.GetComponent<Counter>(id).Value;
        var expectedStates = service.CaptureState().Streams.OrderBy(x => x.Key).ToArray();
        long expectedSequence = session.EventBus.LastSequence;
        session.SetPaused(true); Assert.True(session.TryRestoreHistory(0));
        Assert.Same(world, session.RunningWorld); Assert.Same(service, session.Random);
        Assert.Empty(service.CaptureState().Streams); Assert.Empty(session.EventQueue.GetScheduledEvents());
        Assert.Equal(0, world.GetComponent<Counter>(id).Value);
        trace.Clear(); session.SetPaused(false);
        for (int i = 0; i < 5; i++) session.Step();
        Assert.Equal(expected, trace.ToArray());
        Assert.Equal(expectedCount, world.GetComponent<Counter>(id).Value);
        Assert.Equal(expectedSequence, session.EventBus.LastSequence);
        Assert.Equal(expectedStates, service.CaptureState().Streams.OrderBy(x => x.Key).ToArray());
        Assert.Equal(0, source.GetComponent<Counter>(id).Value);
    }

    [Fact]
    public void MechanismStreams_AreIsolatedBySchedulerId()
    {
        static ulong[] Run(bool extra)
        {
            var session = new SimulationSession(new WorldScene()); var trace = new List<ulong>();
            session.RegisterMechanism("天气", 1, 0, c =>
            {
                if (extra) for (int i = 0; i < 100; i++) c.Random.NextUInt64();
            });
            session.RegisterMechanism("生产", 1, 1, c => trace.Add(c.Random.NextUInt64()));
            session.Start(0);
            for (int i = 0; i < 10; i++) session.Step();
            return trace.ToArray();
        }
        Assert.Equal(Run(false), Run(true));
    }
}