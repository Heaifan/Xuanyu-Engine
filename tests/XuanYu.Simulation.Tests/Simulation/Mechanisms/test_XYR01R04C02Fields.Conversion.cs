using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR01R04C02Fields
{
    [Fact]
    public void Bridge_RejectsInvalidConversionsWithoutChangingExistingValue()
    {
        var world = new WorldScene(); var package = XysPackage.Parse(Source);
        Guid id = Assert.Single(world.DeployXys(package, "tpl.item", default).Instances).Guid;
        var component = package.Components["cmp.data"];
        var count = new XyrXysValueBinding(component, "property.count");
        var flag = new XyrXysValueBinding(component, "property.flag");
        var small = new XyrXysValueBinding(component, "property.small");
        Assert.Throws<NotSupportedException>(() => new XyrXysValueBinding(component, "property.large"));
        Assert.Throws<NotSupportedException>(() => new XyrXysValueBinding(component, "property.text"));
        Assert.Throws<InvalidOperationException>(() => count.Write(world, id, XylValue.FromNumber(2.5)));
        Assert.Throws<OverflowException>(() => count.Write(world, id, XylValue.FromNumber(2147483648d)));
        Assert.Throws<XylException>(() => count.Write(world, id, XylValue.FromBoolean(true)));
        Assert.Throws<XylException>(() => flag.Write(world, id, XylValue.FromNumber(1)));
        Assert.Throws<OverflowException>(() => small.Write(world, id, XylValue.FromNumber(double.MaxValue)));
        Assert.Equal(3d, count.Read(world, id).AsNumber()); Assert.True(flag.Read(world, id).AsBoolean());
        Assert.Equal(1d, small.Read(world, id).AsNumber());
        count.Write(world, id, XylValue.FromNumber(-4)); flag.Write(world, id, XylValue.FromBoolean(false));
        small.Write(world, id, XylValue.FromNumber(2.5));
        Assert.Equal(-4, world.GetXysValue<int>(id, "cmp.data", "property.count"));
        Assert.False(world.GetXysValue<bool>(id, "cmp.data", "property.flag"));
        Assert.Equal(2.5f, world.GetXysValue<float>(id, "cmp.data", "property.small"));
    }

    [Fact]
    public void Model_UsesOwnDefaultsAndRejectsInvalidInputs()
    {
        var model = XylCompiledMathModel.Compile(XylMathModelJson.Deserialize("""
            {"name":"模型","inputs":{"x":3},"formulas":{"y":"x*2"},"outputs":["y"]}
            """));
        var session = new SimulationSession(new WorldScene());
        session.RegisterMechanism(XyrMechanismJson.Deserialize("""{"id":"机制","inputs":{"x":99}}"""), 1, 0, c =>
        {
            Assert.Equal(6d, c.EvaluateModel(model).Outputs["y"].AsNumber());
            Assert.Throws<XylModelException>(() => c.EvaluateModel(model,
                new Dictionary<string, XylValue> { ["x"] = XylValue.FromBoolean(true) }));
            return c.EvaluateModel(model, new Dictionary<string, XylValue> { ["x"] = c.Inputs["x"] });
        });
        XyrMechanismExecution? observed = null;
        session.MechanismExecuted += value => observed = value;
        session.Start(0); session.Step();
        Assert.Equal(198d, observed!.Value.Result.Outputs["y"].AsNumber());
    }
}