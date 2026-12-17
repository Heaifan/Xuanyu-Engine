using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed partial class test_XYR02S03B02XysBindings
{
    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void FieldCompilationPreservesLocalsAndNestedSegments(int depth)
    {
        var (world, entity, registry) = CreateFieldWorld();
        XyrWorkflowStep[] body = [Field("xys.read", entity, "property.amount", "name", "x"),
            Field("xys.write", entity, "property.amount", "value", "x+2"),
            Field("xys.read", entity, "property.amount", "name", "x")];
        for (int i = 0; i < depth; i++)
            body = [new("if", new Dictionary<string, string> { ["condition"] = "true" }, body)];
        XyrWorkflowStep[] steps = [new("set", new Dictionary<string, string> { ["name"] = "x", ["value"] = "99" }),
            .. body, new("output", new Dictionary<string, string> { ["name"] = "answer", ["value"] = "x" })];
        var interpreted = XyrWorkflowCompiler.Compile(steps, registry);
        var whole = XyrCompiledWorkflowCompiler.Compile(steps, registry);
        var split = XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry);
        foreach (Func<XyrMechanismContext, XyrMechanismResult> run in new Func<XyrMechanismContext, XyrMechanismResult>[]
                 { interpreted.Execute, whole.Execute, split.Execute })
        {
            world.SetXysValue(entity, "cmp.data", "property.amount", 10d);
            Assert.Equal(12d, run(FieldContext(world)).Outputs["answer"].AsNumber());
            Assert.Equal(12d, world.GetXysValue<double>(entity, "cmp.data", "property.amount"));
        }
    }

    [Fact]
    public void CompiledFieldsFollowRestoredRunningWorld()
    {
        var (world, entity, registry) = CreateFieldWorld();
        var session = new SimulationSession(world);
        XyrWorkflowStep[] steps = [Field("xys.read", entity, "property.amount", "name", "x"),
            Field("xys.write", entity, "property.amount", "value", "x+1")];
        Assert.Equal(XyrWorkflowExecutionMode.Compiled, session.RegisterWorkflow(new("字段历史"), 1, 0, steps, registry));
        session.Start(42);
        try
        {
            session.EnableHistory(12);
            for (int i = 0; i < 3; i++) session.Step();
            Assert.Equal(13d, session.RunningWorld!.GetXysValue<double>(entity, "cmp.data", "property.amount"));
            session.SetPaused(true);
            Assert.True(session.TryRestoreHistory(1));
            Assert.Equal(11d, session.RunningWorld!.GetXysValue<double>(entity, "cmp.data", "property.amount"));
            session.SetPaused(false);
            session.Step(); session.Step();
            Assert.Equal(13d, session.RunningWorld!.GetXysValue<double>(entity, "cmp.data", "property.amount"));
            Assert.Equal(10d, world.GetXysValue<double>(entity, "cmp.data", "property.amount"));
        }
        finally { session.Stop(); }
    }

    [Fact]
    public void CompiledFieldTypeErrorDoesNotWriteValue()
    {
        var (world, entity, registry) = CreateFieldWorld();
        XyrWorkflowStep[] steps = [Field("xys.write", entity, "property.done", "value", "1")];
        var reference = XyrWorkflowCompiler.Compile(steps, registry);
        var compiled = XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry);
        var expected = Assert.Throws<XylException>(() => reference.Execute(FieldContext(world)));
        var actual = Assert.Throws<XylException>(() => compiled.Execute(FieldContext(world)));
        Assert.Equal(expected.Message, actual.Message);
        Assert.False(world.GetXysValue<bool>(entity, "cmp.data", "property.done"));
    }

    private static (WorldScene World, Guid Entity, XyrWorkflowRegistry Registry) CreateFieldWorld()
    {
        var package = XysPackage.Parse(Source); var world = new WorldScene();
        Guid entity = Assert.Single(world.DeployXys(package, "tpl.item", default).Instances).Guid;
        var registry = XyrWorkflowRegistry.CreateDefault(); XyrXysFieldInstructions.Register(registry, package);
        return (world, entity, registry);
    }

    private static XyrMechanismContext FieldContext(WorldScene world)
    {
        var bus = new XyrEventBus();
        return new(new("字段测试"), world, 1, 30, 1, new XyrRandomService(42).GetStream("字段测试"),
            bus, new XyrEventQueue(bus));
    }
}