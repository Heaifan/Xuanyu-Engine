using System.Collections.Immutable;
using System.Text.Json;
using Xunit;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_XYS01APackage
{
    [Fact]
    public void BlankTemplate_CreatesActualEmptyEntity()
    {
        var package = XysPackage.Parse(XysGolden.Blank);
        var world = new EcsWorld();
        package.Register(world);
        var entity = package.InstantiateBase(world, "tpl.empty");
        Assert.True(world.IsAlive(entity));
        Assert.True(world.TryGetGuid(entity, out _));
        Assert.Equal(1, Assert.Single(world.Query()).Count);
        Assert.Empty(package.Components);
    }

    [Fact]
    public void GoldenPackage_InstantiatesBaseWithTypedDefaultsAndOverrides()
    {
        var package = XysPackage.Parse(XysGolden.Example);
        var world = new EcsWorld();
        package.Register(world);
        var entity = package.InstantiateBase(world, "tpl.object");
        Assert.Equal(10d, world.GetDynamic<double>(entity, "cmp.properties", "amount"));
        Assert.Equal("未命名", world.GetDynamic<string>(entity, "cmp.properties", "label"));
        Assert.Equal("idle", world.GetDynamic<string>(entity, "cmp.properties", "status"));
        Assert.True(world.AddDynamic(entity, "cmp.link"));
        Assert.Null(world.GetDynamic<Guid?>(entity, "cmp.link", "target"));
        Assert.Throws<InvalidOperationException>(() => package.InstantiateBase(world, "tpl.group"));
        Assert.Equal(1, world.Count);
        var restored = XysPackage.Parse(package.ToJson());
        Assert.True(JsonElement.DeepEquals(package.Source, restored.Source));
        Assert.True(restored.Templates["tpl.group"].HasComposition);
    }

    [Theory]
    [InlineData("\"amount\":10", "\"amount\":\"wrong\"")]
    [InlineData("\"default\":\"idle\"", "\"default\":\"missing\"")]
    [InlineData("\"template\":\"tpl.object\"", "\"template\":\"tpl.unknown\"")]
    [InlineData("\"ref\":\"cmp.properties\"", "\"ref\":\"cmp.unknown\"")]
    [InlineData("\"amount\":20", "\"amount\":false")]
    public void InvalidExternalData_IsRejected(string before, string after)
    {
        Assert.Contains(before, XysGolden.Example);
        Assert.Throws<InvalidDataException>(() => XysPackage.Parse(XysGolden.Example.Replace(before, after, StringComparison.Ordinal)));
    }

    [Fact]
    public void SaveAndLoad_PreservesResourceDefinitions()
    {
        string path = Path.GetTempFileName();
        try
        {
            var package = XysPackage.Parse(XysGolden.Example);
            package.Save(path);
            Assert.True(JsonElement.DeepEquals(package.Source, XysPackage.Load(path).Source));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void CustomStructCollectionsAndOptional_CompileToImmutableTypedValues()
    {
        const string json = """
            {"format":"XYS","version":"0.1.0","relationTypes":[],"templates":[],
             "types":[{"id":"type.point","name":"Point","kind":"struct","fields":[
               {"id":"x","name":"X","type":"Int32","default":2}]}],
             "components":[{"id":"cmp.data","name":"Data","fields":[
               {"id":"items","name":"Items","type":{"list":"type.point"},"default":[{}, {"x":4}]},
               {"id":"lookup","name":"Lookup","type":{"map":"UInt64"},"default":{"a":"18446744073709551615"}},
               {"id":"optional","name":"Optional","type":{"optional":"Float64"},"default":null}]}]}
            """;
        var package = XysPackage.Parse(json);
        var world = new EcsWorld(); package.Register(world);
        var entity = world.Create(); world.AddDynamic(entity, "cmp.data");
        var items = world.GetDynamic<ImmutableArray<object?>>(entity, "cmp.data", "items");
        Assert.Equal(2, Assert.IsType<int>(Assert.IsType<ImmutableDictionary<string, object?>>(items[0])["x"]));
        Assert.Equal(4, Assert.IsType<int>(Assert.IsType<ImmutableDictionary<string, object?>>(items[1])["x"]));
        var lookup = world.GetDynamic<ImmutableDictionary<string, object?>>(entity, "cmp.data", "lookup");
        Assert.Equal(ulong.MaxValue, Assert.IsType<ulong>(lookup["a"]));
        Assert.False(world.GetDynamic<XysOptional>(entity, "cmp.data", "optional").HasValue);
    }
}