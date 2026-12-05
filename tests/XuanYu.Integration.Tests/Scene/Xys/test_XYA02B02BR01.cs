using System.Collections.Immutable;
using System.Numerics;
using System.Text.Json.Nodes;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Preview.Persistence;
using XuanYu.Runtime;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02B02BR01
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
        {"id":"property.n","name":"数值","type":"Int32","default":1},
        {"id":"property.long","name":"长整数","type":"Int64","default":"9223372036854775807"},
        {"id":"property.list","name":"列表","type":{"list":"Vector3"},"default":[[1,2,3]]},
        {"id":"property.optional","name":"可选","type":{"optional":"String"},"default":null}],
        "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.n"},{"ref":"property.long"},
        {"ref":"property.list"},{"ref":"property.optional"}]}],"templates":[
        {"id":"tpl.item","name":"物件","components":[{"ref":"cmp.data","values":{"property.n":2}}]},
        {"id":"tpl.group","name":"容器","components":[],"members":[
        {"id":"a","name":"甲","template":"tpl.item"},{"id":"b","name":"乙","template":"tpl.item"}]}]}
        """;

    [Fact]
    public void SaveAndLoadPreservesActualValuesAndStableEntityIdentity()
    {
        using var project = new TestAssetProject();
        string path = Path.Combine(project.Root, "RoundTrip.xyscene");
        var scene = new PreviewScene(project.Root);
        var package = XysPackage.Parse(Source);
        var result = scene.DeployXys(package, "tpl.group", SpatialPosition.FromLocal(10, 20, 3));
        var parent = result.Instances[0].Guid;
        var a = result.Instances[1].Guid;
        var b = result.Instances[2].Guid;
        scene.World.SetXysValue(a, "cmp.data", "property.n", 99);
        scene.World.SetXysValue(a, "cmp.data", "property.long", long.MinValue);
        scene.World.SetXysValue(a, "cmp.data", "property.list", ImmutableArray.Create<object?>(new Vector3(4, 5, 6)));
        scene.World.SetXysValue(a, "cmp.data", "property.optional", new XysOptional(true, "已修改"));
        scene.World.Rename(a, "甲改名");
        scene.SetVisible(b, false);
        SceneFile.Save(scene, path);
        Assert.Equal(5, JsonNode.Parse(File.ReadAllText(path))!["Version"]!.GetValue<int>());
        var loaded = new PreviewScene(project.Root);
        SceneFile.Load(loaded, path);
        Assert.Equal(3, loaded.World.Entities.Count);
        Assert.Equal(scene.World.Find(a), loaded.World.Find(a));
        Assert.Equal(scene.World.Find(b), loaded.World.Find(b));
        Assert.Equal(parent, loaded.World.GetOrganizationParent(a));
        Assert.Equal(parent, loaded.World.GetOrganizationParent(b));
        Assert.Equal(99, loaded.World.GetXysValue<int>(a, "cmp.data", "property.n"));
        Assert.Equal(2, loaded.World.GetXysValue<int>(b, "cmp.data", "property.n"));
        Assert.Equal(long.MinValue, loaded.World.GetXysValue<long>(a, "cmp.data", "property.long"));
        Assert.Equal(new Vector3(4, 5, 6), Assert.IsType<Vector3>(Assert.Single(
            loaded.World.GetXysValue<ImmutableArray<object?>>(a, "cmp.data", "property.list"))));
        Assert.Equal(new XysOptional(true, "已修改"), loaded.World.GetXysValue<XysOptional>(a, "cmp.data", "property.optional"));
        Assert.Equal(EntityRepresentationKind.Point, loaded.GetRepresentation(a));
        loaded.DeployXys(XysPackage.Parse(Source), "tpl.item", default);
        Assert.Equal(4, loaded.World.Entities.Count);
    }

    [Fact]
    public void InvalidDynamicValueDoesNotReplaceCurrentWorld()
    {
        using var project = new TestAssetProject();
        string path = Path.Combine(project.Root, "Invalid.xyscene");
        var scene = new PreviewScene(project.Root);
        var result = scene.DeployXys(XysPackage.Parse(Source), "tpl.item", default);
        Guid id = result.Instances[0].Guid;
        SceneFile.Save(scene, path);
        var json = JsonNode.Parse(File.ReadAllText(path))!;
        json["Xys"]!["Values"]![id.ToString("D")]!["cmp.data"]!["property.n"] = "invalid";
        File.WriteAllText(path, json.ToJsonString());
        var target = new PreviewScene(project.Root);
        var original = target.CreateLogicEntity();
        Assert.Throws<InvalidDataException>(() => SceneFile.Load(target, path));
        Assert.Single(target.World.Entities);
        Assert.NotNull(target.World.Find(original.Id));
        Assert.Single(target.Objects);
    }
}