using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR01R04C01Execution
{
    private readonly record struct Counter(int Value);

    [Fact]
    public void TypedMechanism_UsesExistingSchedulerAndRuntimeWorld()
    {
        var source = new WorldScene(); var id = source.Create("实体").Id;
        source.AddComponent(id, new Counter(0));
        var session = new SimulationSession(source, 10);
        var definition = XyrMechanismJson.Deserialize("""{"id":"累加","inputs":{"step":3}}""");
        var results = new List<XyrMechanismExecution>();
        session.MechanismExecuted += results.Add;
        session.RegisterMechanism("前置", 2, -1, c => c.World.SetComponent(id, new Counter(2)));
        session.RegisterMechanism(definition, 2, 0, c =>
        {
            Assert.Same(session.RunningWorld, c.World);
            Assert.Same(session.EventBus, c.EventBus);
            Assert.Same(session.EventQueue, c.EventQueue);
            Assert.Same(definition, c.Definition);
            Assert.Equal(2L, c.Tick);
            Assert.Equal(10, c.TickRate);
            Assert.Equal((int?)2, c.PeriodTicks);
            Assert.Equal(0.2d, c.ElapsedSeconds);
            Assert.Equal((double?)0.2d, c.DeltaSeconds);
            int next = c.World.GetComponent<Counter>(id).Value + (int)c.Inputs["step"].AsNumber();
            c.World.SetComponent(id, new Counter(next));
            return new XyrMechanismResult(new Dictionary<string, XylValue>
                { ["value"] = XylValue.FromNumber(next) });
        });
        session.Start(42); session.Step();
        Assert.Empty(results);
        session.Step();
        var result = Assert.Single(results);
        Assert.Equal("累加", result.MechanismId);
        Assert.Equal(2L, result.Tick);
        Assert.Equal(5d, result.Result.Outputs["value"].AsNumber());
        Assert.Equal(5, session.RunningWorld!.GetComponent<Counter>(id).Value);
        session.Stop();
        Assert.Equal(0, source.GetComponent<Counter>(id).Value);
    }

    [Fact]
    public void TypedRegistration_PreservesDuplicateAndRunningRules()
    {
        var session = new SimulationSession(new WorldScene());
        var definition = new XyrMechanismDefinition("机制");
        Func<XyrMechanismContext, XyrMechanismResult> run = _ => XyrMechanismResult.Empty;
        Assert.Throws<ArgumentOutOfRangeException>(() => session.RegisterMechanism(definition, 0, 0, run));
        session.RegisterMechanism("机制", 1, 0, _ => { });
        Assert.Throws<ArgumentException>(() => session.RegisterMechanism(definition, 1, 0, run));
        session.Start(0);
        Assert.Throws<InvalidOperationException>(() => session.RegisterMechanism(
            new XyrMechanismDefinition("另一个"), 1, 0, run));
    }

    [Fact]
    public void TypedMechanism_UsesExistingRandomStreamAfterRestart()
    {
        var session = new SimulationSession(new WorldScene());
        var values = new List<ulong>();
        session.RegisterMechanism(new XyrMechanismDefinition("天气"), 1, 0, c =>
        {
            values.Add(c.Random.NextUInt64());
            return XyrMechanismResult.Empty;
        });
        var reference = new XyrRandomService(42).GetStream("mechanism/天气");
        ulong expected = reference.NextUInt64();
        session.Start(42); session.Step(); session.Stop();
        session.Start(42); session.Step();
        Assert.Equal(new[] { expected, expected }, values);
    }

    [Fact]
    public void TypedMechanism_ExceptionUsesExistingFaultPolicy()
    {
        var session = new SimulationSession(new WorldScene());
        var error = new InvalidOperationException("测试机制故障");
        session.RegisterMechanism(new XyrMechanismDefinition("失败"), 1, 0, _ => throw error);
        session.Start(0);
        Assert.Same(error, Assert.Throws<InvalidOperationException>(() => session.Step()));
        Assert.Same(error, session.Fault);
        Assert.True(session.IsPaused);
    }
}