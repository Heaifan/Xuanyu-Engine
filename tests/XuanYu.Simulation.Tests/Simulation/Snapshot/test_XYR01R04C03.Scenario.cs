using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR01R04C03
{
    private const string Component = "cmp.stock";
    private const string AmountField = "property.amount";
    private const string CountField = "property.deliveries";
    private readonly record struct Supply(int Amount);
    private sealed record Scenario(WorldScene Source, Guid[] Entities,
        XyrXysValueBinding Amount, IXylExecutableModel Model);

    private static Scenario CreateScenario(int count)
    {
        var package = XysPackage.Parse("""
            {"format":"XYS","version":"0.2.0","types":[],"properties":[
            {"id":"property.amount","name":"存量","type":"Float64","default":10},
            {"id":"property.deliveries","name":"到货次数","type":"Int32","default":0}],
            "components":[{"id":"cmp.stock","name":"库存","properties":[
            {"ref":"property.amount"},{"ref":"property.deliveries"}]}],
            "templates":[{"id":"tpl.item","name":"仓库","components":[{"ref":"cmp.stock"}]}]}
            """);
        var world = new WorldScene();
        Guid[] entities = Enumerable.Range(0, count).Select(_ =>
            world.DeployXys(package, "tpl.item", default).Instances.Single().Guid).ToArray();
        var model = XylCompiledMathModel.Compile(XylMathModelJson.Deserialize("""
            {"name":"库存变化","inputs":{"x":0,"delta":0},"formulas":{"y":"x+delta"},"outputs":["y"]}
            """));
        return new(world, entities, new XyrXysValueBinding(package.Components[Component], AmountField), model);
    }

    private static SimulationSession CreateSession(Scenario scenario)
    {
        var session = new SimulationSession(scenario.Source);
        var expression = XylExpression.Parse("rate*2");
        var production = XyrMechanismJson.Deserialize("""{"id":"生产","inputs":{"rate":1.5}}""");
        session.RegisterMechanism(production, 4, 0, c =>
        {
            var delta = c.Evaluate(expression); double total = 0;
            foreach (Guid id in c.QueryEntities(Component))
            {
                var result = c.EvaluateModel(scenario.Model, new Dictionary<string, XylValue>
                { ["x"] = c.ReadValue(id, scenario.Amount), ["delta"] = delta });
                c.WriteValue(id, scenario.Amount, result.Outputs["y"]);
                total += result.Outputs["y"].AsNumber();
                c.EventQueue.ScheduleAfter(3, id, new Supply(c.Random.NextInt32(1, 4)));
            }
            return Result(total);
        });
        session.RegisterMechanism(new XyrMechanismDefinition("消耗"), 6, 1, c =>
        {
            double total = 0;
            foreach (Guid id in c.QueryEntities(Component))
            {
                double value = c.ReadField<double>(id, Component, AmountField) - 1;
                c.WriteField(id, Component, AmountField, value); total += value;
            }
            return Result(total);
        });
        session.RegisterEventMechanism<Supply>(new("到货"), (c, e) =>
        {
            Guid id = e.SourceId!.Value;
            double value = c.ReadField<double>(id, Component, AmountField) + e.Data.Amount + c.Random.NextInt32(1, 4);
            c.WriteField(id, Component, AmountField, value);
            c.WriteField(id, Component, CountField, c.ReadField<int>(id, Component, CountField) + 1);
            return Result(value);
        });
        return session;
    }

    private static XyrMechanismResult Result(double value) =>
        new(new Dictionary<string, XylValue> { ["value"] = XylValue.FromNumber(value) });
}