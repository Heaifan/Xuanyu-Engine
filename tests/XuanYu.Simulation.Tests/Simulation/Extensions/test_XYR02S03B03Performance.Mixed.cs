using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02S03B03Performance
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
        {"id":"property.amount","name":"数值","type":"Float64","default":10}],
        "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.amount"}]}],
        "templates":[{"id":"tpl.item","name":"实体","components":[{"ref":"cmp.data"}]}]}
        """;
    private sealed record Growth(WorldScene World, Guid Entity, XyrWorkflowRegistry Registry,
        XyrWorkflowStep[] Steps, Func<XyrMechanismContext, XyrMechanismResult> Native);

    private static Growth CreateGrowth()
    {
        var package = XysPackage.Parse(Source); var world = new WorldScene();
        Guid entity = Assert.Single(world.DeployXys(package, "tpl.item", default).Instances).Guid;
        var field = new XyrXysValueBinding(package.Components["cmp.data"], "property.amount");
        var model = XylCompiledMathModel.Compile(XylMathModelJson.Deserialize("""
            {"name":"增长","inputs":{"x":0,"delta":3},"formulas":{"result":"x+delta"},"outputs":["result"]}
            """));
        var instruction = XyrModelInstruction.Create(Guid.NewGuid(), "增长", model);
        var registry = XyrWorkflowRegistry.CreateDefault(); registry.Register(instruction);
        XyrXysFieldInstructions.Register(registry, package);
        XyrWorkflowStep[] steps = [Field("xys.read", entity, "name", "x"),
            new(instruction.Id, new Dictionary<string, string> { ["in.x"] = "x", ["in.delta"] = "3", ["out.result"] = "y" }),
            Field("xys.write", entity, "value", "y"), Step("output", "result", "y")];
        return new(world, entity, registry, steps, context =>
        {
            var values = new Dictionary<string, XylValue>(2) { ["x"] = context.ReadValue(entity, field),
                ["delta"] = XylValue.FromNumber(3) };
            var result = model.Evaluate(values);
            context.WriteValue(entity, field, result["result"]);
            return new XyrMechanismResult(result);
        });
    }

    private static XyrWorkflowStep Field(string id, Guid entity, string key, string value) =>
        new(id, new Dictionary<string, string> { ["entity"] = entity.ToString("D"), ["component"] = "cmp.data",
            ["field"] = "property.amount", [key] = value });
    private static XyrWorkflowStep Step(string id, string name, string value) =>
        new(id, new Dictionary<string, string> { ["name"] = name, ["value"] = value });
    private static double Amount(WorldScene world, Guid entity) => world.GetXysValue<double>(entity, "cmp.data", "property.amount");
    private static void Reset(WorldScene world, Guid entity) => world.SetXysValue(entity, "cmp.data", "property.amount", 10d);
    private static XyrMechanismContext Context(WorldScene world)
    {
        var bus = new XyrEventBus();
        return new(new("B03-C"), world, 1, 30, 1, new XyrRandomService(42).GetStream("B03-C"), bus, new XyrEventQueue(bus));
    }

    [Fact]
    [Trait("Category", "XYRPerformance")]
    public void MixedExecutorComparison()
    {
        var g = CreateGrowth(); var context = Context(g.World);
        Mode Bind(string name, Func<XyrMechanismContext, XyrMechanismResult> run) =>
            new(name, () => run(context).Outputs["result"].AsNumber(),
                () => Reset(g.World, g.Entity), () => Amount(g.World, g.Entity));
        Compare("混合执行器", [Bind("A-解释", XyrWorkflowCompiler.Compile(g.Steps, g.Registry).Execute),
            Bind("B-整体", XyrCompiledWorkflowCompiler.Compile(g.Steps, g.Registry).Execute),
            Bind("B-分段", XyrCompiledWorkflowCompiler.CompilePartitioned(g.Steps, g.Registry).Execute),
            Bind("C-原生同模型", g.Native)], 128, 4096, GrowthSum, GrowthFinal);
    }
}