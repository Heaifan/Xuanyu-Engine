using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XyrFloat64Binding
{
    private const string Component = "cmp.data", Field = "property.amount";
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
        {"id":"property.amount","name":"数值","type":"Float64","default":10},
        {"id":"property.alternate","name":"其它","type":"Float64","default":2}],
        "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.amount"}]}],
        "templates":[{"id":"tpl.item","name":"实体","components":[{"ref":"cmp.data"}]}]}
        """;

    [Fact]
    public void Float64FieldReadWriteDoesNotAllocate()
    {
        var (world, id, binding, _) = Setup();
        for (int i = 0; i < 2048; i++) binding.Write(world, id, binding.Read(world, id));
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 256; i++) binding.Write(world, id, binding.Read(world, id));
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void Float64PreservesSignedZeroAndTypeErrors()
    {
        var (world, id, binding, _) = Setup();
        foreach (double value in new[] { -0d, 0d, double.Epsilon, -double.MaxValue, double.MaxValue })
        {
            binding.Write(world, id, XylValue.FromNumber(value));
            Assert.Equal(BitConverter.DoubleToInt64Bits(value), BitConverter.DoubleToInt64Bits(binding.Read(world, id).AsNumber()));
        }
        var expected = Assert.Throws<XylException>(() => XylValue.FromBoolean(false).AsNumber());
        var actual = Assert.Throws<XylException>(() => binding.Write(world, id, XylValue.FromBoolean(false)));
        Assert.Equal((expected.Message, expected.Position), (actual.Message, actual.Position));
        Assert.Equal(double.MaxValue, binding.Read(world, id).AsNumber());
        var invalidEntity = Guid.Empty;
        var first = Assert.Throws<XylException>(() => binding.Write(world, invalidEntity, XylValue.FromBoolean(true)));
        Assert.Equal(-1, first.Position);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void ReadRejectsNonFiniteDynamicField(double value)
    {
        var (world, id, binding, _) = Setup();
        world.SetXysValue(id, Component, Field, value);
        var expected = Assert.Throws<XylException>(() => XylValue.FromNumber(value));
        var actual = Assert.Throws<XylException>(() => binding.Read(world, id));
        Assert.Equal((expected.Message, expected.Position), (actual.Message, actual.Position));
        Assert.Equal(BitConverter.DoubleToInt64Bits(value), BitConverter.DoubleToInt64Bits(world.GetXysValue<double>(id, Component, Field)));
    }

    [Fact]
    public void MissingEntityComponentAndFieldPreserveErrors()
    {
        var (world, id, binding, component) = Setup();
        var noComponent = world.Create("无组件").Id;
        var other = XysPackage.Parse(Source.Replace("{\"ref\":\"property.amount\"}", "{\"ref\":\"property.alternate\"}"));
        var noField = new XyrXysValueBinding(other.Components[Component], "property.alternate");
        CheckReadWrite(world, Guid.Empty, binding, component.Fields[Field], component);
        CheckReadWrite(world, noComponent, binding, component.Fields[Field], component);
        CheckReadWrite(world, id, noField, other.Components[Component].Fields["property.alternate"], other.Components[Component]);
        Assert.Throws<KeyNotFoundException>(() => new XyrXysValueBinding(component, "missing"));
    }

    private static void CheckReadWrite(WorldScene world, Guid id, XyrXysValueBinding binding, XysField field, XysComponent component)
    {
        var er = Assert.Throws<KeyNotFoundException>(() => world.ReadXysField(id, component, field));
        var ew = Assert.Throws<KeyNotFoundException>(() => world.WriteXysField(id, component, field, 1d));
        Assert.Equal(er.Message, Assert.Throws<KeyNotFoundException>(() => binding.Read(world, id)).Message);
        Assert.Equal(ew.Message, Assert.Throws<KeyNotFoundException>(() => binding.Write(world, id, XylValue.FromNumber(1))).Message);
    }

    private static (WorldScene World, Guid Id, XyrXysValueBinding Binding, XysComponent Component) Setup()
    {
        var package = XysPackage.Parse(Source);
        var component = package.Components[Component];
        var world = new WorldScene();
        var id = world.DeployXys(package, "tpl.item", default).Instances.Single().Guid;
        return (world, id, new(component, Field), component);
    }
}
