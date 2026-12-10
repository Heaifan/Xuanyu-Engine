using Xunit;
using XuanYu.Runtime;
using XuanYu.World;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R01C01
{
    private readonly record struct Counter(int Value);

    [Fact]
    public void FixedTicks_DispatchAtIndependentPeriods()
    {
        var session = new SimulationSession(new WorldScene());
        var fast = new List<long>();
        var seconds = new List<XyrTickContext>();
        var slow = new List<long>();
        session.RegisterMechanism("fast", 1, 0, c => fast.Add(c.Tick));
        session.RegisterMechanism("second", 30, 0, seconds.Add);
        session.RegisterMechanism("slow", 300, 0, c => slow.Add(c.Tick));
        session.Start();
        Assert.Empty(fast);
        for (int i = 0; i < 300; i++) session.Step();
        Assert.Equal(Enumerable.Range(1, 300).Select(i => (long)i), fast);
        Assert.Equal(10, seconds.Count);
        Assert.Equal(30L, seconds[0].Tick);
        Assert.Equal(300L, seconds[^1].Tick);
        Assert.Equal(1d, seconds[0].DeltaSeconds);
        Assert.Equal(10d, seconds[^1].ElapsedSeconds);
        Assert.Equal(300L, Assert.Single(slow));
        Assert.Equal(10d, session.ElapsedSeconds);
    }

    [Fact]
    public void SameTick_UsesOrderThenRegistrationOrder()
    {
        var session = new SimulationSession(new WorldScene());
        var calls = new List<string>();
        session.RegisterMechanism("late", 2, 10, _ => calls.Add("late"));
        session.RegisterMechanism("first", 1, -1, _ => calls.Add("first"));
        session.RegisterMechanism("second", 2, -1, _ => calls.Add("second"));
        session.Start();
        session.Step(); session.Step();
        Assert.Equal(new[] { "first", "first", "second", "late" }, calls);
    }

    [Fact]
    public void Restart_ResetsTickPhaseAndKeepsEditorIsolated()
    {
        var editor = new WorldScene();
        var id = editor.Create("测试实体").Id;
        editor.AddComponent(id, new Counter(0));
        var session = new SimulationSession(editor);
        session.RegisterMechanism("counter", 2, 0, c =>
        {
            int value = c.World.GetComponent<Counter>(id).Value;
            c.World.SetComponent(id, new Counter(value + 1));
        });
        session.Start();
        session.Step(); session.Step(); session.Step();
        var first = Assert.IsType<WorldScene>(session.RunningWorld);
        Assert.Equal(new Counter(1), first.GetComponent<Counter>(id));
        Assert.Equal(new Counter(0), editor.GetComponent<Counter>(id));
        session.Stop(); session.Start();
        var next = Assert.IsType<WorldScene>(session.RunningWorld);
        Assert.NotSame(first, next);
        Assert.Equal(0L, session.TickCount);
        session.Step();
        Assert.Equal(new Counter(0), next.GetComponent<Counter>(id));
        session.Step();
        Assert.Equal(new Counter(1), next.GetComponent<Counter>(id));
    }

    [Fact]
    public void Registration_RejectsInvalidInputsAndRunningChanges()
    {
        var session = new SimulationSession(new WorldScene());
        Action<XyrTickContext> mechanism = _ => { };
        Assert.Throws<ArgumentException>(() => session.RegisterMechanism("", 1, 0, mechanism));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.RegisterMechanism("zero", 0, 0, mechanism));
        Assert.Throws<ArgumentNullException>(() => session.RegisterMechanism("null", 1, 0, null!));
        session.RegisterMechanism("valid", 1, 0, mechanism);
        Assert.Throws<ArgumentException>(() => session.RegisterMechanism("valid", 2, 0, mechanism));
        session.Start();
        Assert.Throws<InvalidOperationException>(() => session.RegisterMechanism("new", 1, 0, mechanism));
    }
}