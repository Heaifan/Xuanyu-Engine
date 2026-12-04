using XuanYu.Editor.Preview;
using XuanYu.Editor.Xyv;
using XuanYu.Runtime;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYS02AWorldDeployment
{
    private static XysPackage Package(Guid? asset = null)
    {
        const string source = """
            {"format":"XYS","version":"0.2.0","types":[],"properties":[{"id":"property.n","name":"数值","type":"Int32","default":1}],
            "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.n"}]}],"templates":[
            {"id":"tpl.item","name":"物件","components":[{"ref":"cmp.data","values":{"property.n":2}}]},
            {"id":"tpl.group","name":"容器","components":[],"members":[{"id":"a","name":"甲","template":"tpl.item","overrides":{"values":{"cmp.data":{"property.n":7}}}},{"id":"b","name":"乙","template":"tpl.item"}]},
            {"id":"tpl.root","name":"房间","components":[],"members":[{"id":"g","name":"容器","template":"tpl.group"}]}]}
            """;
        var root = System.Text.Json.Nodes.JsonNode.Parse(source)!;
        if (asset is Guid id) root["templates"]![0]!["representation"] = new System.Text.Json.Nodes.JsonObject
        { ["asset"] = id.ToString("D"), ["sizeMode"] = "pixels", ["size"] = 32 };
        return XysPackage.Parse(root.ToJsonString());
    }
    [Fact]
    public void RecursiveDeploymentUsesRealSceneIdentityAndIndependentValues()
    {
        var scene = new PreviewScene(); var package = Package(); string source = package.ToJson();
        var old = scene.CreateLogicEntity(); var position = SpatialPosition.FromLocal(10, 20, 0);
        var first = scene.DeployXys(package, "tpl.root", position);
        var second = scene.DeployXys(package, "tpl.root", position);
        Assert.Equal(4, first.Instances.Count); Assert.Equal(9, scene.Objects.Count);
        Assert.Equal(9, scene.World.Entities.Count); Assert.NotNull(scene.World.Find(old.Id));
        Assert.Empty(first.Instances.Select(i => i.Guid).Intersect(second.Instances.Select(i => i.Guid)));
        foreach (var result in new[] { first, second })
        {
            var nodes = result.Instances.ToDictionary(i => i.Entity);
            foreach (var node in result.Instances)
            {
                Assert.Equal(position, scene.World.Find(node.Guid)!.Transform.Spatial);
                Assert.Contains(scene.Objects, o => o.Id == node.Guid);
                Assert.Equal(node.Parent is EntityId parent ? (Guid?)nodes[parent].Guid : null,
                    scene.World.GetOrganizationParent(node.Guid));
                Assert.Equal(EntityRepresentationKind.Point, scene.GetRepresentation(node.Guid));
                Assert.NotNull(scene.GetActiveMesh(node.Guid));
            }
        }
        Guid a = first.Instances[2].Guid, b = first.Instances[3].Guid;
        Assert.Equal("甲", scene.World.Find(a)!.Name);
        Assert.Equal(7, scene.World.GetXysValue<int>(a, "cmp.data", "property.n"));
        Assert.Equal(2, scene.World.GetXysValue<int>(b, "cmp.data", "property.n"));
        scene.World.SetXysValue(a, "cmp.data", "property.n", 99);
        Assert.Equal(7, scene.World.GetXysValue<int>(second.Instances[2].Guid, "cmp.data", "property.n"));
        Assert.Equal(2, scene.World.GetXysValue<int>(b, "cmp.data", "property.n"));
        Assert.Equal(source, package.ToJson());
        var single = scene.DeployXys(package, "tpl.item", position);
        Assert.Single(single.Instances);
        Assert.Equal(2, scene.World.GetXysValue<int>(single.Instances[0].Guid, "cmp.data", "property.n"));
        Assert.Equal(single.Instances[0].Guid, scene.SelectedId);
    }
    [Fact]
    public void ManagedSvgBindsSharedMeshAndTemplateSize()
    {
        using var isolated = new TestAssetProject();
        var scene = new PreviewScene(isolated.Root); var library = scene.ManagedAssetLibrary;
        library.EnsureTypedRoots();
        string folder = library.CreateFolder(VectorAssetLibrary.Elements, "xys-deploy-" + Guid.NewGuid().ToString("N"));
        try
        {
            var doc = new XyvDocument(); doc.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10'><rect width='10' height='10'/></svg>");
            string path = library.SaveTyped(folder, "Item", doc);
            var package = Package(library.GetOrCreateId(path));
            var result = scene.DeployXys(package, "tpl.group", default);
            Guid a = result.Instances[1].Guid, b = result.Instances[2].Guid;
            Assert.Equal(EntityRepresentationKind.Symbol, scene.GetRepresentation(a));
            Assert.Equal(path, scene.GetSymbolAsset(a)!.SourcePath);
            Assert.Same(scene.GetActiveMesh(a), scene.GetActiveMesh(b));
            Assert.Equal(new BillboardStyle(32, true), scene.GetSymbolStyle(a));
            Assert.Equal(EntityRepresentationKind.Point, scene.GetRepresentation(result.Instances[0].Guid));
        }
        finally { Directory.Delete(Path.Combine(library.DirectoryPath, folder), true); }
    }

    [Fact]
    public void ReparsedPackageCanDeployButMissingAssetAndChangedSchemaCannot()
    {
        using var isolated = new TestAssetProject();
        var scene = new PreviewScene(isolated.Root); var package = Package();
        scene.DeployXys(package, "tpl.item", default);
        var changed = System.Text.Json.Nodes.JsonNode.Parse(package.ToJson())!;
        changed["templates"]![0]!["components"]![0]!["values"]!["property.n"] = 8;
        var next = scene.DeployXys(XysPackage.Parse(changed.ToJsonString()), "tpl.item", default);
        Assert.Equal(8, scene.World.GetXysValue<int>(next.Instances[0].Guid, "cmp.data", "property.n"));
        changed["properties"]![0]!["type"] = "Float64";
        Assert.Throws<InvalidOperationException>(() => scene.DeployXys(XysPackage.Parse(changed.ToJsonString()), "tpl.item", default));
        Assert.Throws<InvalidOperationException>(() => scene.DeployXys(Package(Guid.NewGuid()), "tpl.item", default));
        Assert.Equal(2, scene.Objects.Count); Assert.Equal(2, scene.World.Entities.Count);
    }
}