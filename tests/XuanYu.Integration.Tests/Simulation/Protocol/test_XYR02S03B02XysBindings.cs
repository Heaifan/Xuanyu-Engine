using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B02XysBindings
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
        {"id":"property.amount","name":"数值","type":"Float64","default":10},
        {"id":"property.flag","name":"开关","type":"Bool","default":true},
        {"id":"property.done","name":"完成","type":"Bool","default":false},
        {"id":"property.large","name":"长整数","type":"Int64","default":"9007199254740993"}],
        "components":[{"id":"cmp.data","name":"数据","properties":[
        {"ref":"property.amount"},{"ref":"property.flag"},{"ref":"property.done"},{"ref":"property.large"}]}],
        "templates":[{"id":"tpl.item","name":"实体","components":[{"ref":"cmp.data"}]}]}
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RealWorldAndAssetUseExplicitFieldsAcrossTicks(bool traced)
    {
        using var temp = new TestAssetProject(); var project = new ProjectContext();
        project.Create(temp.Root, "Project"); var resources = project.Resources!;
        string path = resources.CreateXylMathModel("Growth", XylMathModelJson.Deserialize("""
            {"name":"增长","inputs":{"x":0,"delta":3,"enabled":false},
             "formulas":{"y":"x+delta","ok":{"expression":"enabled","type":"boolean"}},"outputs":["y","ok"]}
            """));
        var model = resources.CreateXyrModelInstruction(resources.ReadIdentity(path)!.Value);
        var package = XysPackage.Parse(Source); var world = new WorldScene();
        Guid entity = Assert.Single(world.DeployXys(package, "tpl.item", default).Instances).Guid;
        Guid other = Assert.Single(world.DeployXys(package, "tpl.item", default).Instances).Guid;
        var registry = XyrWorkflowRegistry.CreateDefault(); registry.Register(model);
        XyrXysFieldInstructions.Register(registry, package);
        var draft = new XyrWorkflowDraft();
        draft.Load([Field("xys.read", entity, "property.amount", "name", "x"),
            Field("xys.read", entity, "property.flag", "name", "enabled")]);
        var step = draft.InsertWithMatchingInputs(XyrWorkflowSlot.Root(2), model, registry);
        Assert.Equal("x", step.Arguments["in.x"]); Assert.Equal("enabled", step.Arguments["in.enabled"]);
        Assert.Equal("3", step.Arguments["in.delta"]);
        draft.Load([.. draft.Steps, Field("xys.write", entity, "property.amount", "value", "y"),
            Field("xys.write", entity, "property.done", "value", "ok"),
            new XyrWorkflowStep("output", new Dictionary<string, string> { ["name"] = "result", ["value"] = "y" })]);
        var session = new SimulationSession(world); var results = new List<XyrMechanismExecution>();
        session.MechanismExecuted += results.Add; var trace = traced ? new XyrWorkflowTrace() : null;
        var mode = session.RegisterWorkflow(new("增长"), 1, 0, draft.Steps, registry, trace);
        Assert.Equal(traced ? XyrWorkflowExecutionMode.Traced : XyrWorkflowExecutionMode.Interpreted, mode);
        if (!traced) Assert.Contains("未提供编译发射器", session.LastWorkflowFallbackReason!);
        session.Start(42); session.Step(); session.Step();
        Assert.Equal(new[] { 13d, 16d }, results.Select(r => r.Result.Outputs["result"].AsNumber()));
        var running = session.RunningWorld!;
        Assert.Equal(16d, running.GetXysValue<double>(entity, "cmp.data", "property.amount"));
        Assert.True(running.GetXysValue<bool>(entity, "cmp.data", "property.done"));
        Assert.Equal(10d, running.GetXysValue<double>(other, "cmp.data", "property.amount"));
        Assert.False(running.GetXysValue<bool>(other, "cmp.data", "property.done"));
        Assert.Equal(10d, world.GetXysValue<double>(entity, "cmp.data", "property.amount"));
        Assert.False(world.GetXysValue<bool>(entity, "cmp.data", "property.done"));
        if (trace is not null) Assert.Equal(new[] { 13d, 16d }, trace.Entries.Where(e => e.StepId == step.Id)
            .Select(e => e.VariablesAfter["y"].AsNumber()));
        session.Stop();
    }

    [Fact]
    public void InvalidBindingIsRejectedDuringWorkflowPreparation()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        XyrXysFieldInstructions.Register(registry, XysPackage.Parse(Source));
        Assert.Throws<ArgumentException>(() => XyrWorkflowCompiler.Compile(
            [Field("xys.read", Guid.Empty, "property.amount", "name", "x")], registry));
        Assert.Throws<ArgumentException>(() => XyrWorkflowCompiler.Compile(
            [Field("xys.write", Guid.NewGuid(), "property.unknown", "value", "1")], registry));
        Assert.Throws<NotSupportedException>(() => XyrWorkflowCompiler.Compile(
            [Field("xys.read", Guid.NewGuid(), "property.large", "name", "x")], registry));
    }

    private static XyrWorkflowStep Field(string id, Guid entity, string field, string key, string value) =>
        new(id, new Dictionary<string, string> { ["entity"] = entity.ToString("D"),
            ["component"] = "cmp.data", ["field"] = field, [key] = value });
}