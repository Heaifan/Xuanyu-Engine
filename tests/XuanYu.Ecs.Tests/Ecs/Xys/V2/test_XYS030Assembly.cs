using Xunit;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.Ecs.Tests;

public sealed class test_XYS030Assembly
{
    private static readonly Guid Property = Guid.NewGuid();
    private static readonly Guid Component = Guid.NewGuid();
    private static readonly Guid Template = Guid.NewGuid();

    private static XysAssetDocument Asset(string kind, string id, string fields) =>
        XysAssetDocument.Parse($$"""{"format":"XYS","version":"0.3.0","kind":"{{kind}}","definition":{"id":"{{id}}","name":"测试",{{fields}} } }""");

    private static Dictionary<Guid, XysAssetDocument> Assets() => new()
    {
        [Property] = Asset("property", "property.hp", "\"type\":\"Int32\",\"default\":100"),
        [Component] = Asset("component", "cmp.hp", $"\"properties\":[{{\"ref\":\"{Property:D}\"}}]"),
        [Template] = Asset("template", "tpl.unit", $"\"components\":[{{\"ref\":\"{Component:D}\",\"values\":{{\"{Property:D}\":80}}}}]")
    };

    [Fact]
    public void AssemblesAndInstantiates()
    {
        var assets = Assets();
        var package = XysAssetAssembler.Assemble(Template, id => assets.GetValueOrDefault(id));
        var world = new EcsWorld();
        package.Register(world);
        var entity = package.Instantiate(world, "tpl.unit").Root;
        Assert.Equal(80, world.GetDynamic<int>(entity, "cmp.hp", "property.hp"));
        Assert.Contains(Property.ToString("D"), assets[Component].ToJson());
    }

    [Fact]
    public void MissingDependencyIsRejected()
    {
        var assets = Assets(); assets.Remove(Property);
        Assert.Throws<InvalidDataException>(() => XysAssetAssembler.Assemble(Template, id => assets.GetValueOrDefault(id)));
    }

    [Fact]
    public void WrongKindIsRejected()
    {
        var assets = Assets(); assets[Property] = assets[Component];
        Assert.Throws<InvalidDataException>(() => XysAssetAssembler.Assemble(Template, id => assets.GetValueOrDefault(id)));
    }
}