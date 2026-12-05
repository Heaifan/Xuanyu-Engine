using System.Security.Cryptography;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xys;
using XuanYu.Editor.Xyv;
using XuanYu.World.Ecs;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA03CDeletionIsolation
{
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
        {"id":"property.n","name":"数值","type":"Int32","default":1}],
        "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.n"}]}],
        "templates":[{"id":"tpl.item","name":"成员","components":[{"ref":"cmp.data"}]},
        {"id":"tpl.group","name":"测试组","components":[],"members":[
        {"id":"a","name":"甲","template":"tpl.item"},{"id":"b","name":"乙","template":"tpl.item"}]}]}
        """;

    [Fact]
    public void InstanceDeletionKeepsPackageAndIdentityAcrossProjectLifecycle()
    {
        using var first = new TestAssetProject(); using var second = new TestAssetProject();
        var wb = new Workbench();
        wb.CreateProject(first.Root, "First", r => r.AppendStarterResources(null));
        var resources = wb.Project.Resources!;
        var doc = new XysEditDocument(); doc.Open(Source);
        string path = resources.CreateEntityPackage("entities", doc);
        Guid packageId = resources.ReadIdentity(path)!.Value;
        var graphic = new XyvDocument(); graphic.AddRectangle(40, 40, 20, 10);
        string svg = resources.Graphics.SaveTyped("", "Probe", graphic);
        string[] paths = [path, path + ".asset-id", svg, svg + ".asset-id"];
        var hashes = paths.Select(Hash).ToArray();
        var loaded = new XysEditDocument();
        Assert.Equal(packageId, resources.OpenEntityPackage(path, loaded));
        var a = wb.Scene.DeployXys(loaded.Package, "tpl.group", default).Instances;
        var b = wb.Scene.DeployXys(loaded.Package, "tpl.group", default).Instances;
        Guid root = a[0].Guid, child = a[1].Guid, survivor = a[2].Guid;
        Guid other = b[1].Guid;
        wb.World.SetXysValue(other, "cmp.data", "property.n", 99);
        Assert.True(wb.Scene.Delete(child));
        Assert.Null(wb.World.Find(child)); Assert.Equal(root, wb.World.GetOrganizationParent(survivor));
        Assert.Equal(hashes, paths.Select(Hash).ToArray());
        Assert.True(wb.Scene.Delete(root));
        Assert.Null(wb.World.Find(root)); Assert.Null(wb.World.GetOrganizationParent(survivor));
        Assert.Equal(hashes, paths.Select(Hash).ToArray());
        wb.SaveProjectScene(); wb.CloseProject();
        Assert.Equal(hashes, paths.Select(Hash).ToArray());
        wb.CreateProject(second.Root, "Second", r => r.AppendStarterResources(null));
        Assert.Empty(wb.Project.Resources!.EntityPackageFiles()); Assert.Null(wb.World.Find(other));
        wb.CloseProject(); wb.OpenProject(first.Root);
        Assert.Equal(hashes, paths.Select(Hash).ToArray());
        Assert.Null(wb.World.Find(root)); Assert.Null(wb.World.Find(child));
        Assert.NotNull(wb.World.Find(survivor)); Assert.Null(wb.World.GetOrganizationParent(survivor));
        Assert.Equal(99, wb.World.GetXysValue<int>(other, "cmp.data", "property.n"));
        var reopened = new XysEditDocument();
        Assert.Equal(packageId, wb.Project.Resources!.OpenEntityPackage(path, reopened));
        var again = wb.Scene.DeployXys(reopened.Package, "tpl.group", default).Instances;
        Assert.Equal(3, again.Count);
        Assert.Equal(1, wb.World.GetXysValue<int>(again[1].Guid, "cmp.data", "property.n"));
        Assert.Empty(again.Select(i => i.Guid).Intersect(a.Concat(b).Select(i => i.Guid)));
        wb.CloseProject(); Assert.Equal(hashes, paths.Select(Hash).ToArray());
    }

    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
}