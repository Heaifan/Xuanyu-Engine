using Xunit;
using XuanYu.Runtime;
using XuanYu.World;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R01C03
{
    private readonly record struct Counter(int Value);

    [Fact]
    public void DifferentTimeControls_ProduceIdenticalOrderedMechanismsAndWorldState()
    {
        var editor = new WorldScene();
        var id = editor.Create("测试实体").Id;
        editor.AddComponent(id, new Counter(0));
        var fixedSteps = new SimulationSession(editor);
        var variable = new SimulationSession(editor);
        var a = new List<(long Tick, string Mechanism)>();
        var b = new List<(long Tick, string Mechanism)>();
        Register(fixedSteps, id, a);
        Register(variable, id, b);
        fixedSteps.Start(); variable.Start();
        for (int i = 0; i < 91; i++) fixedSteps.Step();
        Assert.Equal(30L, variable.Advance(TimeSpan.FromSeconds(1)));
        variable.SetPaused(true);
        Assert.Equal(0L, variable.Advance(TimeSpan.FromMinutes(1)));
        variable.Step();
        variable.SetSpeed(2m); variable.SetPaused(false);
        Assert.Equal(60L, variable.Advance(TimeSpan.FromSeconds(1)));
        Assert.Equal(91L, variable.TickCount);
        Assert.Equal(0m, variable.PendingTickUnits);
        Assert.Equal(a.ToArray(), b.ToArray());
        Assert.Equal(166, b.Count);
        Assert.Equal(new[] { "fast", "second", "third" }, b.Where(x => x.Tick == 6).Select(x => x.Mechanism));
        Assert.Equal(fixedSteps.RunningWorld!.GetComponent<Counter>(id), variable.RunningWorld!.GetComponent<Counter>(id));
        Assert.Equal(new Counter(0), editor.GetComponent<Counter>(id));
        var expected = variable.RunningWorld!.GetComponent<Counter>(id);
        variable.Stop(); b.Clear(); variable.Start();
        for (int i = 0; i < 91; i++) variable.Step();
        Assert.Equal(a.ToArray(), b.ToArray());
        Assert.Equal(expected, variable.RunningWorld!.GetComponent<Counter>(id));
    }

    private static void Register(SimulationSession session, Guid id, List<(long Tick, string Mechanism)> trace)
    {
        session.RegisterMechanism("third", 3, 5, c => Apply(c, id, "third", 7, trace));
        session.RegisterMechanism("fast", 1, 0, c => Apply(c, id, "fast", 1, trace));
        session.RegisterMechanism("second", 2, 0, c =>
        {
            trace.Add((c.Tick, "second"));
            int value = c.World.GetComponent<Counter>(id).Value;
            c.World.SetComponent(id, new Counter(value * 2 % 10007));
        });
    }

    private static void Apply(XyrTickContext c, Guid id, string name, int amount,
        List<(long Tick, string Mechanism)> trace)
    {
        trace.Add((c.Tick, name));
        int value = c.World.GetComponent<Counter>(id).Value;
        c.World.SetComponent(id, new Counter(value + amount));
    }
}