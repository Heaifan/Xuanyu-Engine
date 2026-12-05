using System.Numerics;
using XuanYu.Editor.Preview;
using XuanYu.World;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYS02BR03AAnnotations
{
    private static (PreviewScene Scene, Guid Parent, Guid Child) Deploy()
    {
        var scene = new PreviewScene();
        var package = XysPackage.Parse("""
            {"format":"XYS","version":"0.2.0","types":[],"properties":[],"components":[],"templates":[
            {"id":"tpl.item","name":"成员","components":[]},
            {"id":"tpl.group","name":"测试组","components":[],"members":[
            {"id":"a","name":"组员","template":"tpl.item"}]}]}
            """);
        var result = scene.DeployXys(package, "tpl.group", default);
        return (scene, result.Instances[0].Guid, result.Instances[1].Guid);
    }

    [Fact]
    public void ProjectedNodesReadActualNamesPositionsAndOrganization()
    {
        var (scene, parent, child) = Deploy();
        scene.SetTransform(child, new Transform(new Vector3(.5f, 0, .5f), Quaternion.Identity, Vector3.One));
        var nodes = scene.CaptureEntityOverlay(Matrix4x4.Identity, 800, 600);
        var root = Assert.Single(nodes, n => n.Id == parent);
        var member = Assert.Single(nodes, n => n.Id == child);
        Assert.Equal("测试组", root.Name); Assert.Equal("组员", member.Name);
        Assert.Equal(parent, member.Parent);
        Assert.Equal(new Vector2(600, 300), member.Center);
        Assert.Equal(305f, member.LabelY, 3);
        scene.Rename(child, "新名称");
        scene.SetOrganizationParent(child, null);
        member = Assert.Single(scene.CaptureEntityOverlay(Matrix4x4.Identity, 800, 600), n => n.Id == child);
        Assert.Equal("新名称", member.Name); Assert.Null(member.Parent);
    }

    [Fact]
    public void InvisibleDeletedAndOffscreenNodesAreNotCaptured()
    {
        var (scene, parent, child) = Deploy();
        scene.SetVisible(parent, false);
        Assert.Equal(child, Assert.Single(scene.CaptureEntityOverlay(Matrix4x4.Identity, 800, 600)).Id);
        scene.SetVisible(parent, true);
        scene.SetTransform(child, new Transform(new Vector3(4, 0, .5f), Quaternion.Identity, Vector3.One));
        Assert.Equal(parent, Assert.Single(scene.CaptureEntityOverlay(Matrix4x4.Identity, 800, 600)).Id);
        scene.Delete(parent);
        scene.SetTransform(child, new Transform(new Vector3(0, 0, .5f), Quaternion.Identity, Vector3.One));
        var remaining = Assert.Single(scene.CaptureEntityOverlay(Matrix4x4.Identity, 800, 600));
        Assert.Equal(child, remaining.Id); Assert.Null(remaining.Parent);
        Assert.Empty(scene.CaptureEntityOverlay(Matrix4x4.Identity, 0, 600));
    }
}