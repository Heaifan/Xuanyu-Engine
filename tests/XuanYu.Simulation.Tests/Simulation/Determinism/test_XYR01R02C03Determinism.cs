using XuanYu.Runtime;
using XuanYu.World;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R02C03Determinism(ITestOutputHelper output)
{
    private readonly record struct Counter(int Value);

    [Fact]
    public void DifferentTimeControlsProduceSameEventsAndWorldState()
    {
        var editor = new WorldScene();
        var id = editor.Create("事件测试实体").Id;
        editor.AddComponent(id, new Counter(0));
        var fixedRun = Run(editor, id, false);
        var mixedRun = Run(editor, id, true);
        Assert.Equal(new (long Tick, long Sequence, int Value)[]
        {
            (2, 1, 1), (3, 2, 2), (5, 3, 2)
        }, fixedRun.Trace);
        Assert.Equal(fixedRun.Trace, mixedRun.Trace);
        Assert.Equal(5, fixedRun.Value);
        Assert.Equal(fixedRun.Value, mixedRun.Value);
        Assert.Equal(new Counter(0), editor.GetComponent<Counter>(id));
        output.WriteLine("固定步进与暂停/单步/倍速：事件顺序和运行态 ECS 结果一致，编辑态保持不变。");
    }

    private static ((long Tick, long Sequence, int Value)[] Trace, int Value) Run(
        WorldScene editor, Guid id, bool mixed)
    {
        var session = new SimulationSession(editor, 10);
        var trace = new List<(long, long, int)>();
        session.RegisterMechanism("预约机制", 2, 0, _ =>
            session.EventQueue.ScheduleAfter(1, id, 2));
        session.Start();
        var world = session.RunningWorld!;
        using var sub = session.EventBus.Subscribe<int>(e =>
        {
            Assert.Equal<Guid?>(id, e.SourceId);
            trace.Add((e.Tick, e.Sequence, e.Data));
            int value = world.GetComponent<Counter>(id).Value;
            world.SetComponent(id, new Counter(value + e.Data));
        });
        session.EventQueue.ScheduleAt(2, id, 1);
        if (mixed)
        {
            Assert.Equal(2L, session.Advance(TimeSpan.FromMilliseconds(200)));
            session.SetPaused(true);
            Assert.Equal(0L, session.Advance(TimeSpan.FromHours(1)));
            Assert.Single(trace);
            session.Step();
            Assert.True(session.IsPaused);
            session.SetSpeed(2m);
            session.SetPaused(false);
            Assert.Equal(3L, session.Advance(TimeSpan.FromMilliseconds(150)));
        }
        else
        {
            for (int i = 0; i < 6; i++) session.Step();
        }
        Assert.Equal(6L, session.TickCount);
        Assert.Equal(6L, session.EventQueue.CurrentTick);
        Assert.Equal(1, session.EventQueue.Count);
        return (trace.ToArray(), world.GetComponent<Counter>(id).Value);
    }
}