using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_XYSV201Properties
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],
         "properties":[{"id":"property.name","name":"姓名","type":"String","default":"未命名"},
                       {"id":"property.age","name":"年龄","type":"Int32","default":18}],
         "components":[{"id":"cmp.person","name":"人员","properties":[{"ref":"property.name"},{"ref":"property.age","default":20}]},
                       {"id":"cmp.character","name":"角色","properties":[{"ref":"property.name"},{"ref":"property.age"}]}],
         "templates":[{"id":"tpl.driver","name":"驾驶员","components":[{"ref":"cmp.person","values":{"property.age":26}}]},
                      {"id":"tpl.person","name":"普通人员","components":[{"ref":"cmp.person"}]},
                      {"id":"tpl.character","name":"角色","components":[{"ref":"cmp.character"}]}]}
        """;

    [Fact]
    public void SharedPropertyAndLocalDefaults_InstantiateActualEcs()
    {
        var package = XysPackage.Parse(Source);
        Assert.Equal(2, package.Properties.Count);
        var property = package.Properties["property.age"];
        Assert.Equal(18, Assert.IsType<int>(property.DefaultValue));
        Assert.Same(property, package.Components["cmp.character"].Fields["property.age"]);
        Assert.Equal(20, Assert.IsType<int>(package.Components["cmp.person"].Fields["property.age"].DefaultValue));
        var world = new EcsWorld(); package.Register(world);
        var driver = package.InstantiateBase(world, "tpl.driver");
        var person = package.InstantiateBase(world, "tpl.person");
        var character = package.InstantiateBase(world, "tpl.character");
        Assert.Equal(26, world.GetDynamic<int>(driver, "cmp.person", "property.age"));
        Assert.Equal(20, world.GetDynamic<int>(person, "cmp.person", "property.age"));
        Assert.Equal(18, world.GetDynamic<int>(character, "cmp.character", "property.age"));
        Assert.Equal("未命名", world.GetDynamic<string>(driver, "cmp.person", "property.name"));
    }

    [Fact]
    public void PropertyChangeAndReset_PropagateOnlyToInheritedValues()
    {
        var root = JsonNode.Parse(Source)!.AsObject();
        root["properties"]![1]!["default"] = 19;
        root["components"]![0]!["properties"]![1]!.AsObject().Remove("default");
        var package = XysPackage.Parse(root.ToJsonString()); var world = new EcsWorld(); package.Register(world);
        var person = package.InstantiateBase(world, "tpl.person");
        var driver = package.InstantiateBase(world, "tpl.driver");
        var character = package.InstantiateBase(world, "tpl.character");
        Assert.Equal(19, world.GetDynamic<int>(person, "cmp.person", "property.age"));
        Assert.Equal(26, world.GetDynamic<int>(driver, "cmp.person", "property.age"));
        Assert.Equal(19, world.GetDynamic<int>(character, "cmp.character", "property.age"));
    }

    [Fact]
    public void TemplateReset_UsesExistingInstantiationApi()
    {
        var root = JsonNode.Parse(Source)!.AsObject();
        root["templates"]![0]!["components"]![0]!.AsObject().Remove("values");
        var package = XysPackage.Parse(root.ToJsonString()); var world = new EcsWorld(); package.Register(world);
        var first = package.Instantiate(world, "tpl.driver"); var second = package.Instantiate(world, "tpl.driver");
        Assert.Single(first.Instances); Assert.Single(second.Instances); Assert.NotEqual(first.Instances[0].Guid, second.Instances[0].Guid);
        Assert.Equal(20, world.GetDynamic<int>(first.Root, "cmp.person", "property.age"));
        world.SetDynamic(first.Root, "cmp.person", "property.age", 30);
        Assert.Equal(20, world.GetDynamic<int>(second.Root, "cmp.person", "property.age"));
    }

    [Theory]
    [InlineData("\"ref\":\"property.name\"", "\"ref\":\"property.missing\"")]
    [InlineData("\"ref\":\"property.age\",\"default\":20", "\"ref\":\"property.name\"")]
    [InlineData("\"default\":20", "\"default\":\"wrong\"")]
    [InlineData("\"default\":18", "\"default\":false")]
    [InlineData("\"property.age\":26", "\"property.age\":\"wrong\"")]
    public void InvalidPropertyDefinitionsAndReferences_AreRejected(string before, string after)
    {
        Assert.Contains(before, Source);
        Assert.Throws<InvalidDataException>(() => XysPackage.Parse(Source.Replace(before, after, StringComparison.Ordinal)));
    }

    [Fact]
    public void RoundTripAndLegacyVersion_IsRejected()
    {
        var package = XysPackage.Parse(Source);
        Assert.True(JsonElement.DeepEquals(package.Source, XysPackage.Parse(package.ToJson()).Source));
        Assert.Throws<InvalidDataException>(() => XysPackage.Parse(Source.Replace("0.2.0", "0.1.0", StringComparison.Ordinal)));
        string path = Path.GetTempFileName();
        try { File.WriteAllText(path, Source.Replace("0.2.0", "0.1.0", StringComparison.Ordinal)); Assert.Throws<InvalidDataException>(() => XysPackage.Load(path)); }
        finally { File.Delete(path); }
        Assert.Throws<InvalidDataException>(() => XysPackage.Parse("""{"format":"XYS","version":"0.1.0","types":[],"components":[],"relationTypes":[],"templates":[]}"""));
    }

    [Fact]
    public void LegacyCount_IsNotSilentlyAccepted()
    {
        var root = JsonNode.Parse(Source)!.AsObject();
        root["templates"]![0]!["members"] = JsonNode.Parse("[{\"id\":\"r1\",\"name\":\"Member\",\"template\":\"tpl.person\",\"count\":2}]");
        Assert.Throws<InvalidDataException>(() => XysPackage.Parse(root.ToJsonString()));
    }
}