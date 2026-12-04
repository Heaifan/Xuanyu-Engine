using Xunit;
using System.Numerics;
using System.Text.Json.Nodes;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_XYS02CInstantiation
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[{"id":"property.n","name":"载量","type":"Float64","default":1},{"id":"property.on","name":"启用","type":"Bool","default":true},{"id":"property.x","name":"数值","type":"Int32","default":4}],"components":[{"id":"cmp.data","name":"设备属性","properties":[{"ref":"property.n"}]},{"id":"cmp.extra","name":"附加属性","properties":[{"ref":"property.on"}]},{"id":"cmp.removed","name":"待移除属性","properties":[{"ref":"property.x"}]}],"templates":[{"id":"tpl.person","name":"驾驶员","components":[{"ref":"cmp.data","values":{"property.n":2}},{"ref":"cmp.removed"}]},{"id":"tpl.vehicle","name":"运输车辆","components":[{"ref":"cmp.data","values":{"property.n":3}}],"members":[{"id":"crew1","name":"驾驶员","template":"tpl.person","overrides":{"removeComponents":["cmp.removed"],"addComponents":[{"ref":"cmp.extra"}],"values":{"cmp.data":{"property.n":7}}}},{"id":"crew2","name":"驾驶员","template":"tpl.person","overrides":{"removeComponents":["cmp.removed"],"addComponents":[{"ref":"cmp.extra"}],"values":{"cmp.data":{"property.n":7}}}}]},{"id":"tpl.fleet","name":"运输车队","components":[],"members":[{"id":"vehicle1","name":"运输车辆","template":"tpl.vehicle","overrides":{"values":{"cmp.data":{"property.n":9}}}},{"id":"vehicle2","name":"运输车辆","template":"tpl.vehicle","overrides":{"values":{"cmp.data":{"property.n":9}}}},{"id":"vehicle3","name":"运输车辆","template":"tpl.vehicle","overrides":{"values":{"cmp.data":{"property.n":9}}}}]}]}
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
        { Assert.True(world.IsAlive(item.Entity)); Assert.True(world.TryGetId(item.Guid, out var id)); Assert.Equal(item.Entity, id); }
        var vehicles = result.Instances.Where(x => x.Parent == root.Entity).ToArray();
        Assert.Equal(3, vehicles.Length); Assert.Equal(3, vehicles.Select(x => x.SlotId).Distinct().Count());
        foreach (var vehicle in vehicles)
        {
            Assert.Equal(9d, world.GetDynamic<double>(vehicle.Entity, "cmp.data", "property.n"));
            var crew = result.Instances.Where(x => x.Parent == vehicle.Entity).ToArray();
            Assert.Equal(2, crew.Length); Assert.Equal(2, crew.Select(x => x.SlotId).Distinct().Count());
            foreach (var person in crew)
            {
                Assert.Equal(7d, world.GetDynamic<double>(person.Entity, "cmp.data", "property.n"));
                Assert.True(world.GetDynamic<bool>(person.Entity, "cmp.extra", "property.on"));
                Assert.False(world.HasDynamic(person.Entity, "cmp.removed"));
            }
        }
        world.SetDynamic(vehicles[0].Entity, "cmp.data", "property.n", 99d);
        Assert.Equal(9d, world.GetDynamic<double>(vehicles[1].Entity, "cmp.data", "property.n"));
        var again = package.Instantiate(world, "tpl.fleet");
        Assert.Equal(20, world.Count); Assert.NotEqual(root.Guid, again.Instances[0].Guid);
        Assert.Equal(9d, world.GetDynamic<double>(again.Instances[1].Entity, "cmp.data", "property.n"));
        var standalone = package.Instantiate(world, "tpl.person");
        Assert.Single(standalone.Instances); Assert.Equal(2d, world.GetDynamic<double>(standalone.Root, "cmp.data", "property.n"));
        Assert.True(world.HasDynamic(standalone.Root, "cmp.removed")); Assert.False(world.HasDynamic(standalone.Root, "cmp.extra"));
        var field = package.Components["cmp.data"].Fields["property.n"];
        Assert.Equal(99d, Assert.IsType<double>(field.Type.Get(world, vehicles[0].Entity, "cmp.data", "property.n")));
    }
    [Theory]
    [InlineData("relations")]
    [InlineData("bindings")]
    public void LegacyNestedLinks_RejectAtParse(string key)
    {
        var root = JsonNode.Parse(Source)!.AsObject(); root["templates"]![0]![key] = new JsonArray();
        Assert.Throws<InvalidDataException>(() => XysPackage.Parse(root.ToJsonString()));
    }
    [Fact]
    public void IncompatibleSchemasAndExcessiveCounts_RejectBeforeCreatingEntities()
    {
        var package = XysPackage.Parse(Source); var world = new EcsWorld();
        XysPackage.Parse(Source.Replace("Float64", "Int32", StringComparison.Ordinal)).Register(world);
        Assert.Throws<InvalidOperationException>(() => package.Instantiate(world, "tpl.fleet")); Assert.Equal(0, world.Count);
        var root = JsonNode.Parse(Source)!.AsObject(); var templates = root["templates"]!.AsArray();
        string child = "tpl.person";
        for (int i = 0; i < 31; i++)
        {
            string id = "tpl.level" + i;
            templates.Add(new JsonObject { ["id"] = id, ["name"] = id, ["components"] = new JsonArray(),
                ["members"] = new JsonArray(new JsonObject { ["id"] = "a", ["name"] = "A", ["template"] = child },
                    new JsonObject { ["id"] = "b", ["name"] = "B", ["template"] = child }) }); child = id;
        }
        var huge = XysPackage.Parse(root.ToJsonString()); var other = new EcsWorld(); huge.Register(other);
        Assert.Throws<InvalidOperationException>(() => huge.Instantiate(other, child)); Assert.Equal(0, other.Count);
    }
}