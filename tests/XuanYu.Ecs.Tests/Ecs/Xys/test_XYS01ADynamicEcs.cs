using Xunit;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_XYS01ADynamicEcs
{
    private readonly record struct NativePosition(int X);
    [Fact]
    public void DynamicAndStaticColumns_SurviveTransitionsAndSwapBack()
    {
        var package = XysPackage.Parse(XysGolden.Example);
        var world = new EcsWorld(); package.Register(world);
        var a = package.InstantiateBase(world, "tpl.object"); var b = package.InstantiateBase(world, "tpl.object");
        world.SetDynamic(a, "cmp.properties", "property.amount", 31d);
        world.SetDynamic(b, "cmp.properties", "property.amount", 42d);
        world.Add(a, new NativePosition(8));
        Assert.Equal(42d, world.GetDynamic<double>(b, "cmp.properties", "property.amount"));
        world.AddDynamic(a, "cmp.link"); world.Remove<NativePosition>(a); world.RemoveDynamic(a, "cmp.link");
        Assert.Equal(31d, world.GetDynamic<double>(a, "cmp.properties", "property.amount"));
        Assert.Equal(2, Assert.Single(world.Query(package.Components["cmp.properties"].Schema.ComponentType)).Count);
        world.Destroy(a);
        Assert.Equal(42d, world.GetDynamic<double>(b, "cmp.properties", "property.amount"));
        Assert.True(world.RemoveDynamic(b, "cmp.properties")); Assert.False(world.HasDynamic(b, "cmp.properties"));
        Assert.True(world.AddDynamic(b, "cmp.properties"));
        Assert.Equal(0d, world.GetDynamic<double>(b, "cmp.properties", "property.amount"));
    }
    [Fact]
    public void DynamicSchemaIdentity_SeparatesSameTypedFieldsAndQueries()
    {
        var world = new EcsWorld();
        var a = new DynamicComponentSchema("cmp.a", [new DynamicField<double>("value", 1d)]);
        var b = new DynamicComponentSchema("cmp.b", [new DynamicField<double>("value", 2d)]);
        world.RegisterDynamic(a); world.RegisterDynamic(b);
        var entity = world.Create(); world.AddDynamic(entity, a.Id); world.AddDynamic(entity, b.Id);
        var table = Assert.Single(world.Query(a.ComponentType, b.ComponentType));
        Assert.Equal(1d, table.GetDynamicColumn<double>(a.Id, "value")[0]);
        Assert.Equal(2d, table.GetDynamicColumn<double>(b.Id, "value")[0]);
        world.SetDynamic(entity, a.Id, "value", 3d);
        Assert.Equal(2d, world.GetDynamic<double>(entity, b.Id, "value"));
        Assert.Throws<ArgumentException>(() => world.RegisterDynamic(a));
    }
    [Fact]
    public void Clone_PreservesIdentityAndSeparatesDynamicColumns()
    {
        var package = XysPackage.Parse(XysGolden.Example);
        var world = new EcsWorld(); package.Register(world);
        var entity = package.InstantiateBase(world, "tpl.object");
        Assert.True(world.TryGetGuid(entity, out var guid));
        world.SetDynamic(entity, "cmp.properties", "property.label", "original");
        var clone = world.Clone(); Assert.True(clone.TryGetId(guid, out var copy));
        clone.SetDynamic(copy, "cmp.properties", "property.label", "clone");
        Assert.Equal("original", world.GetDynamic<string>(entity, "cmp.properties", "property.label"));
        Assert.True(clone.AddDynamic(copy, "cmp.link")); Assert.False(world.HasDynamic(entity, "cmp.link"));
        Assert.True(clone.RemoveDynamic(copy, "cmp.properties")); Assert.True(world.HasDynamic(entity, "cmp.properties"));
    }
}