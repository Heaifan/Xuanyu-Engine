using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed partial class test_XYR02S03B05PreviewIsolation
{
    private static (WorldScene World, Guid Entity, XyrWorkflowRegistry Registry) CreateWorld()
    {
        var package = XysPackage.Parse("""
            {"format":"XYS","version":"0.2.0","types":[],"properties":[
            {"id":"property.amount","name":"数值","type":"Float64","default":10}],
            "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.amount"}]}],
            "templates":[{"id":"tpl.item","name":"实体","components":[{"ref":"cmp.data"}]}]}
            """);
        var world = new WorldScene();
        var entity = Assert.Single(world.DeployXys(package, "tpl.item", default).Instances).Guid;
        var registry = XyrWorkflowRegistry.CreateDefault();
        XyrXysFieldInstructions.Register(registry, package);
        return (world, entity, registry);
    }

    private static XyrWorkflowStep Field(string id, Guid entity, string key, string value) =>
        new(id, new Dictionary<string, string> { ["entity"] = entity.ToString("D"),
            ["component"] = "cmp.data", ["field"] = "property.amount", [key] = value });

    private static XyrWorkflowStep Step(string id, params (string Key, string Value)[] args) =>
        new(id, args.ToDictionary(p => p.Key, p => p.Value));

    private static XyrWorkflowDraft Draft(Guid entity, string increment)
    {
        var draft = new XyrWorkflowDraft();
        draft.Load([Field("xys.read", entity, "name", "x"),
            Field("xys.write", entity, "value", "x+" + increment),
            Field("xys.read", entity, "name", "x"), Step("output", ("name", "result"), ("value", "x"))]);
        return draft;
    }

    private static double Amount(WorldScene world, Guid entity) =>
        world.GetXysValue<double>(entity, "cmp.data", "property.amount");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PreviewWritesOnlyItsOwnWorld(bool traced)
    {
        var (world, entity, registry) = CreateWorld();
        var session = new SimulationSession(world);
        session.RegisterWorkflow(new("正式机制"), 1, 0, Draft(entity, "1").Steps, registry);
        session.Start(42);
        try
        {
            session.Step();
            var trace = traced ? new XyrWorkflowTrace() : null;
            var mode = XyrWorkflowExecutionMode.Interpreted;
            var result = XyrWorkflowPreview.Run(Draft(entity, "100"), registry, trace, m => mode = m, null, world);
            Assert.Equal(traced ? XyrWorkflowExecutionMode.Traced : XyrWorkflowExecutionMode.Compiled, mode);
            Assert.Equal(110d, result.Result.Outputs["result"].AsNumber());
            Assert.Equal(10d, Amount(world, entity));
            Assert.Equal(11d, Amount(session.RunningWorld!, entity));
            Assert.Equal(1L, session.TickCount);
            if (trace is not null) Assert.Equal(4, trace.Entries.Count);
            session.Step();
            Assert.Equal(12d, Amount(session.RunningWorld!, entity));
        }
        finally { session.Stop(); }
    }
}