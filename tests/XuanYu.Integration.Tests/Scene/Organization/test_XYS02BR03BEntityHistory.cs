using System.Numerics;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Xyv;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYS02BR03BEntityHistory
{
    private static (PreviewScene Scene, Guid Root, Guid Child) Deploy()
    {
        var scene = new PreviewScene();
        var package = XysPackage.Parse("""
            {"format":"XYS","version":"0.2.0","types":[],"properties":[
            {"id":"property.n","name":"数值","type":"Int32","default":10}],
            "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.n"}]}],
            "templates":[{"id":"tpl.item","name":"成员","components":[{"ref":"cmp.data"}]},
            {"id":"tpl.group","name":"测试组","components":[],"members":[
            {"id":"a","name":"甲","template":"tpl.item"}]}]}
            """);
        var result = scene.DeployXys(package, "tpl.group", default);
        return (scene, result.Instances[0].Guid, result.Instances[1].Guid);
    }

    [Fact]
    public void CopyGroupPreservesActualValuesAndIndependentIdentity()
    {
        var (scene, root, child) = Deploy();
        scene.World.SetXysValue(child, "cmp.data", "property.n", 99);
        scene.SetTransform(child, Transform.Identity with { Position = new Vector3(4, 5, 6) });
        scene.SetVisible(child, false);
        var copy = scene.CopyEntity(root, true)!.Value;
        var member = Assert.Single(scene.World.GetOrganizationChildren(copy));
        Assert.NotEqual(root, copy); Assert.NotEqual(child, member);
        Assert.Equal(99, scene.World.GetXysValue<int>(member, "cmp.data", "property.n"));
        Assert.Equal(scene.World.Find(child)!.Transform, scene.World.Find(member)!.Transform);
        Assert.False(scene.World.Find(member)!.IsVisible);
        Assert.Equal(EntityRepresentationKind.Point, scene.GetRepresentation(member));
        scene.UndoTransform(); Assert.Null(scene.World.Find(copy)); Assert.Null(scene.World.Find(member));
        scene.RedoTransform(); Assert.Equal(copy, scene.World.GetOrganizationParent(member));
        scene.World.SetXysValue(member, "cmp.data", "property.n", 100);
        Assert.Equal(99, scene.World.GetXysValue<int>(child, "cmp.data", "property.n"));
    }

    [Fact]
    public void DeleteNodeAndGroupRestoreExactIdsAndRelations()
    {
        var (scene, root, child) = Deploy();
        scene.World.SetXysValue(child, "cmp.data", "property.n", 99);
        Assert.True(scene.Delete(root)); Assert.Null(scene.World.GetOrganizationParent(child));
        scene.UndoTransform(); Assert.Equal(root, scene.World.GetOrganizationParent(child));
        Assert.True(scene.DeleteEntityGroup(root)); Assert.Empty(scene.Objects);
        scene.UndoTransform(); Assert.Equal(root, scene.World.GetOrganizationParent(child));
        Assert.Equal(99, scene.World.GetXysValue<int>(child, "cmp.data", "property.n"));
        Assert.Equal(EntityRepresentationKind.Point, scene.GetRepresentation(child));
        scene.RedoTransform(); Assert.Empty(scene.World.Entities);
    }

    [Fact]
    public void CopySingleAndRenameReparentShareHistory()
    {
        var (scene, root, child) = Deploy();
        var copy = scene.CopyEntity(root)!.Value;
        Assert.Empty(scene.World.GetOrganizationChildren(copy));
        scene.Rename(child, "新名称");
        scene.SetOrganizationParent(child, copy);
        scene.UndoTransform(); Assert.Equal(root, scene.World.GetOrganizationParent(child));
        scene.UndoTransform(); Assert.Equal("甲", scene.World.Find(child)!.Name);
        scene.UndoTransform(); Assert.Null(scene.World.Find(copy));
        scene.RedoTransform(); scene.RedoTransform(); scene.RedoTransform();
        Assert.Equal("新名称", scene.World.Find(child)!.Name);
        Assert.Equal(copy, scene.World.GetOrganizationParent(child));
    }

    [Fact]
    public void CopyAndDeleteKeepManagedGraphicAndStyle()
    {
        using var project = new TestAssetProject();
        var scene = new PreviewScene(project.Root);
        var document = new XyvDocument(); document.AddRectangle(40, 40, 20, 10);
        string svg = scene.ManagedAssetLibrary.SaveTyped("", "Probe", document);
        var item = scene.CreateLogicEntity(); scene.BindSymbol(item.Id, svg);
        scene.SetSymbolStyle(item.Id, new BillboardStyle(40, true));
        var data = File.ReadAllBytes(svg); var identity = File.ReadAllBytes(svg + ".asset-id");
        var copy = scene.CopyEntity(item.Id)!.Value;
        Assert.Same(scene.GetActiveMesh(item.Id), scene.GetActiveMesh(copy));
        Assert.True(scene.Delete(copy)); scene.UndoTransform();
        Assert.Equal(new BillboardStyle(40, true), scene.GetSymbolStyle(copy));
        Assert.Equal(scene.GetSymbolAsset(item.Id)!.Id, scene.GetSymbolAsset(copy)!.Id);
        Assert.Equal(data, File.ReadAllBytes(svg)); Assert.Equal(identity, File.ReadAllBytes(svg + ".asset-id"));
    }
}