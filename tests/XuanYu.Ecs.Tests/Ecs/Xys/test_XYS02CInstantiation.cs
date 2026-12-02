using System.Numerics;
using Xunit;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_XYS02CInstantiation
{
    private const string Source = """
        {"format":"XYS","version":"0.1.0","types":[],"relationTypes":[],
         "components":[{"id":"cmp.data","name":"设备属性","fields":[{"id":"n","name":"载量","type":"Float64","default":1}]},
         {"id":"cmp.extra","name":"附加属性","fields":[{"id":"on","name":"启用","type":"Bool","default":true}]},
         {"id":"cmp.removed","name":"待移除属性","fields":[{"id":"x","name":"数值","type":"Int32","default":4}]}],
         "templates":[{"id":"tpl.person","name":"驾驶员","components":[{"ref":"cmp.data","values":{"n":2}},{"ref":"cmp.removed"}]},
         {"id":"tpl.vehicle","name":"运输车辆","components":[{"ref":"cmp.data","values":{"n":3}}],"members":[
         {"id":"crew","name":"驾驶员","template":"tpl.person","count":2,"overrides":{"removeComponents":["cmp.removed"],
         "addComponents":[{"ref":"cmp.extra"}],"values":{"cmp.data":{"n":7}}}}]},
         {"id":"tpl.fleet","name":"运输车队","components":[],"members":[{"id":"vehicles","name":"运输车辆","template":"tpl.vehicle","count":3,
         "overrides":{"values":{"cmp.data":{"n":9}}}}]}]}
        """;

    [Fact]
    public void RecursiveExpansion_CreatesIndependentEntitiesAndMemberOverrides()
    {
        var package = XysPackage.Parse(Source); var world = new EcsWorld(); package.Register(world);
        var result = package.Instantiate(world, "tpl.fleet");
        Assert.Equal(new BigInteger(10), package.Templates["tpl.fleet"].EntityCount);
        Assert.Equal(10, world.Count); Assert.Equal(10, result.Instances.Count);
        Assert.Equal(10, result.Instances.Select(x => x.Guid).Distinct().Count());
        var root = result.Instances[0]; Assert.Equal(root.Entity, result.Root); Assert.Null(root.Parent);
        foreach (var item in result.Instances)
        {
            Assert.True(world.IsAlive(item.Entity)); Assert.True(world.TryGetId(item.Guid, out var id));
            Assert.Equal(item.Entity, id);
        }
        var vehicles = result.Instances.Where(x => x.Parent == root.Entity).ToArray();
        Assert.Equal(3, vehicles.Length);
        Assert.Equal(new[] { 0, 1, 2 }, vehicles.Select(x => x.SlotIndex).ToArray());
        foreach (var vehicle in vehicles)
        {
            Assert.Equal("vehicles", vehicle.SlotId); Assert.Equal(9d, world.GetDynamic<double>(vehicle.Entity, "cmp.data", "n"));
            var crew = result.Instances.Where(x => x.Parent == vehicle.Entity).ToArray();
            Assert.Equal(2, crew.Length); Assert.Equal(new[] { 0, 1 }, crew.Select(x => x.SlotIndex).ToArray());
            foreach (var person in crew)
            {
                Assert.Equal("crew", person.SlotId); Assert.Equal(7d, world.GetDynamic<double>(person.Entity, "cmp.data", "n"));
                Assert.True(world.GetDynamic<bool>(person.Entity, "cmp.extra", "on"));
                Assert.False(world.HasDynamic(person.Entity, "cmp.removed"));
            }
        }
        world.SetDynamic(vehicles[0].Entity, "cmp.data", "n", 99d);
        Assert.Equal(9d, world.GetDynamic<double>(vehicles[1].Entity, "cmp.data", "n"));
        var again = package.Instantiate(world, "tpl.fleet");
        Assert.Equal(20, world.Count); Assert.NotEqual(root.Guid, again.Instances[0].Guid);
        Assert.Equal(9d, world.GetDynamic<double>(again.Instances[1].Entity, "cmp.data", "n"));
        var standalone = package.Instantiate(world, "tpl.person");
        Assert.Single(standalone.Instances); Assert.Equal(2d, world.GetDynamic<double>(standalone.Root, "cmp.data", "n"));
        Assert.True(world.HasDynamic(standalone.Root, "cmp.removed")); Assert.False(world.HasDynamic(standalone.Root, "cmp.extra"));
        var field = package.Components["cmp.data"].Fields["n"];
        Assert.Equal(99d, Assert.IsType<double>(field.Type.Get(world, vehicles[0].Entity, "cmp.data", "n")));
    }

    [Fact]
    public void DeferredNestedLinks_RejectBeforeCreatingAnyEntity()
    {
        string source = Source.Replace("\"relationTypes\":[]", "\"relationTypes\":[{\"id\":\"rel.link\",\"name\":\"连接\"}]", StringComparison.Ordinal)
            .Replace("\"id\":\"tpl.person\",\"name\":\"驾驶员\"", "\"id\":\"tpl.person\",\"name\":\"驾驶员\",\"relations\":[{\"id\":\"link\",\"type\":\"rel.link\",\"from\":[],\"to\":[]}]", StringComparison.Ordinal);
        var package = XysPackage.Parse(source); var world = new EcsWorld(); package.Register(world);
        world.Create();
        Assert.Throws<InvalidOperationException>(() => package.Instantiate(world, "tpl.fleet"));
        Assert.Equal(1, world.Count);
    }

    [Fact]
    public void IncompatibleSchemasAndExcessiveCounts_RejectBeforeCreatingEntities()
    {
        var package = XysPackage.Parse(Source); var world = new EcsWorld();
        XysPackage.Parse(Source).Register(world);
        Assert.Throws<InvalidOperationException>(() => package.Instantiate(world, "tpl.fleet"));
        Assert.Equal(0, world.Count);
        var huge = XysPackage.Parse(Source.Replace("\"count\":3", "\"count\":2147483647", StringComparison.Ordinal));
        var other = new EcsWorld(); huge.Register(other);
        Assert.Throws<InvalidOperationException>(() => huge.Instantiate(other, "tpl.fleet"));
        Assert.Equal(0, other.Count);
    }
}