using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR01R04C02Fields
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
        {"id":"property.amount","name":"数值","type":"Float64","default":10},
        {"id":"property.count","name":"数量","type":"Int32","default":3},
        {"id":"property.flag","name":"开关","type":"Bool","default":true},
        {"id":"property.small","name":"浮点","type":"Float32","default":1},
        {"id":"property.large","name":"长整数","type":"Int64","default":"9007199254740993"},
        {"id":"property.text","name":"文本","type":"String","default":"原始"}],
        "components":[{"id":"cmp.data","name":"数据","properties":[
        {"ref":"property.amount"},{"ref":"property.count"},{"ref":"property.flag"},
        {"ref":"property.small"},{"ref":"property.large"},{"ref":"property.text"}]}],
        "templates":[{"id":"tpl.item","name":"实体","components":[{"ref":"cmp.data"}]}]}
        """;

    [Fact]
    public void XysAndXyl_UseRealRuntimeEntitiesAndCompiledModel()
    {
        var source = new WorldScene(); var package = XysPackage.Parse(Source);
        Guid id = Assert.Single(source.DeployXys(package, "tpl.item", default).Instances).Guid;
        source.Create("无组件");
        var amount = new XyrXysValueBinding(package.Components["cmp.data"], "property.amount");
        var flag = new XyrXysValueBinding(package.Components["cmp.data"], "property.flag");
        var model = XylCompiledMathModel.Compile(XylMathModelJson.Deserialize("""
            {"name":"增长","inputs":{"x":0,"delta":0},"formulas":{"y":"x+delta"},"outputs":["y"]}
            """));
        var expression = XylExpression.Parse("rate*2");
        var definition = XyrMechanismJson.Deserialize("""{"id":"增长","inputs":{"rate":1.5}}""");
        var session = new SimulationSession(source); var results = new List<XyrMechanismExecution>();
        session.MechanismExecuted += results.Add;
        session.RegisterMechanism(definition, 2, 0, c =>
        {
            Guid entity = Assert.Single(c.QueryEntities("cmp.data"));
            Assert.Equal(id, entity); Assert.True(c.ReadValue(entity, flag).AsBoolean());
            var result = c.EvaluateModel(model, new Dictionary<string, XylValue>
                { ["x"] = c.ReadValue(entity, amount), ["delta"] = c.Evaluate(expression) });
            c.WriteValue(entity, amount, result.Outputs["y"]);
            c.WriteField(entity, "cmp.data", "property.text", "运行中");
            long large = c.ReadField<long>(entity, "cmp.data", "property.large");
            c.WriteField(entity, "cmp.data", "property.large", large + 1);
            return result;
        });
        session.Start(42); for (int i = 0; i < 4; i++) session.Step();
        var world = session.RunningWorld!;
        Assert.Equal(new[] { 13d, 16d }, results.Select(r => r.Result.Outputs["y"].AsNumber()));
        Assert.Equal(16d, world.GetXysValue<double>(id, "cmp.data", "property.amount"));
        Assert.Equal(9007199254740995L, world.GetXysValue<long>(id, "cmp.data", "property.large"));
        Assert.Equal("运行中", world.GetXysValue<string>(id, "cmp.data", "property.text"));
        Assert.Equal(10d, source.GetXysValue<double>(id, "cmp.data", "property.amount"));
        Assert.Equal(9007199254740993L, source.GetXysValue<long>(id, "cmp.data", "property.large"));
        Assert.Equal("原始", source.GetXysValue<string>(id, "cmp.data", "property.text"));
    }
}