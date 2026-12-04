using System.Text.Json.Nodes;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Xyv;
using XuanYu.Runtime;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYS02ASchemaReuse
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[{"id":"type.mode","name":"Mode","kind":"enum","members":[{"id":"a","name":"A","value":0}]}],
        "properties":[{"id":"property.n","name":"N","type":"Int32","default":1},{"id":"property.mode","name":"Mode","type":"type.mode","default":"a"}],
        "components":[{"id":"cmp.data","name":"Data","properties":[{"ref":"property.n"},{"ref":"property.mode"}]}],
        "templates":[{"id":"tpl.item","name":"Item","components":[{"ref":"cmp.data"}]},
        {"id":"tpl.group","name":"Group","components":[],"members":[{"id":"a","name":"A","template":"tpl.item"},{"id":"b","name":"B","template":"tpl.item"}]}]}
        """;

    [Fact]
    public void ReparseAfterBindingAssetAndEditingOverrides_CanDeployInSameScene()
    {
        using var isolated = new TestAssetProject();
        var scene = new PreviewScene(isolated.Root); var package = XysPackage.Parse(Source);
        var first = scene.DeployXys(package, "tpl.item", default).Instances[0].Guid;
        scene.World.SetXysValue(first, "cmp.data", "property.n", 77);
        var library = scene.ManagedAssetLibrary; library.EnsureTypedRoots();
        string folder = library.CreateFolder(VectorAssetLibrary.Elements, "xys-r03-" + Guid.NewGuid().ToString("N"));
        try
        {
            var doc = new XyvDocument(); doc.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10'><rect width='10' height='10'/></svg>");
            string path = library.SaveTyped(folder, "Item", doc);
            var root = JsonNode.Parse(package.ToJson())!;
            root["templates"]![1]!["representation"] = new JsonObject
            { ["asset"] = library.GetOrCreateId(path).ToString("D"), ["sizeMode"] = "pixels", ["size"] = 48 };
            root["templates"]![1]!["members"]![0]!["overrides"] = JsonNode.Parse("""{"values":{"cmp.data":{"property.n":9}}}""");
            var group = scene.DeployXys(XysPackage.Parse(root.ToJsonString()), "tpl.group", default);
            Assert.Equal(3, group.Instances.Count); Assert.Equal(4, scene.Objects.Count);
            Assert.Equal(77, scene.World.GetXysValue<int>(first, "cmp.data", "property.n"));
            Assert.Equal(9, scene.World.GetXysValue<int>(group.Instances[1].Guid, "cmp.data", "property.n"));
            Assert.Equal(1, scene.World.GetXysValue<int>(group.Instances[2].Guid, "cmp.data", "property.n"));
            Assert.Equal(EntityRepresentationKind.Point, scene.GetRepresentation(first));
            Assert.Equal(path, scene.GetSymbolAsset(group.Instances[0].Guid)!.SourcePath);
            Assert.Equal(new BillboardStyle(48, true), scene.GetSymbolStyle(group.Instances[0].Guid));
            var again = scene.DeployXys(XysPackage.Parse(root.ToJsonString()), "tpl.group", default);
            Assert.Empty(group.Instances.Select(i => i.Guid).Intersect(again.Instances.Select(i => i.Guid)));
        }
        finally { Directory.Delete(Path.Combine(library.DirectoryPath, folder), true); }
    }

    [Theory]
    [InlineData("type")]
    [InlineData("default")]
    [InlineData("enum")]
    public void ActualDefinitionChangesRejectWithoutCreatingObjects(string change)
    {
        var scene = new PreviewScene(); var package = XysPackage.Parse(Source);
        var first = scene.DeployXys(package, "tpl.item", default).Instances[0].Guid;
        var root = JsonNode.Parse(package.ToJson())!;
        if (change == "type") root["properties"]![0]!["type"] = "Float64";
        else if (change == "default") root["properties"]![0]!["default"] = 2;
        else root["types"]![0]!["members"]!.AsArray().Add(JsonNode.Parse("""{"id":"b","name":"B","value":1}"""));
        Assert.Throws<InvalidOperationException>(() => scene.DeployXys(XysPackage.Parse(root.ToJsonString()), "tpl.group", default));
        Assert.Single(scene.Objects); Assert.Single(scene.World.Entities);
        Assert.Equal(1, scene.World.GetXysValue<int>(first, "cmp.data", "property.n"));
    }
}