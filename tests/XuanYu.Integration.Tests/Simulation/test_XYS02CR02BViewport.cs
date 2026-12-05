using System.Numerics;
using Xunit;
using XuanYu.Editor.Pages;
using XuanYu.World;
using XuanYu.World.Xys;

namespace XuanYu.World.Tests;

public sealed class test_XYS02CR02BViewport
{
    [Fact]
    public void RuntimeSelectionHighlightsOnlyRuntimeDraws()
    {
        var wb = new Workbench(use3D: true);
        var cube = wb.Scene.CreateCube();
        var terrain = wb.Scene.Objects.First();
        wb.Scene.Select(terrain.Id);
        wb.StartSimulation();
        wb.SelectRuntimeEntity(cube.Id);
        Assert.Equal(cube.Id, wb.RuntimeSelectedId);
        Assert.True(Assert.Single(wb.ViewportDraws(800, 600), d => d.Mesh.AssetId == "builtin/cube").Selected);
        Assert.Equal(terrain.Id, wb.Scene.SelectedId);
        wb.SelectRuntimeEntity(null);
        Assert.False(Assert.Single(wb.ViewportDraws(800, 600), d => d.Mesh.AssetId == "builtin/cube").Selected);
        wb.SelectRuntimeEntity(cube.Id);
        wb.StopSimulation();
        Assert.Null(wb.RuntimeSelectedId);
        Assert.Equal(terrain.Id, wb.Scene.SelectedId);
        Assert.False(Assert.Single(wb.ViewportDraws(800, 600), d => d.Mesh.AssetId == "builtin/cube").Selected);
    }

    [Fact]
    public void RuntimeAnnotationsReadRuntimeNamePositionAndParent()
    {
        var wb = new Workbench(use3D: true);
        var package = XysPackage.Parse("""
            {"format":"XYS","version":"0.2.0","types":[],"properties":[],"components":[],"templates":[
            {"id":"tpl.item","name":"成员","components":[]},
            {"id":"tpl.group","name":"测试组","components":[],"members":[
            {"id":"a","name":"组员","template":"tpl.item"}]}]}
            """);
        var result = wb.Scene.DeployXys(package, "tpl.group", default);
        Guid parent = result.Instances[0].Guid, child = result.Instances[1].Guid;
        wb.Scene.SetTransform(child, new Transform(new Vector3(.5f, 0, .5f), Quaternion.Identity, Vector3.One));
        wb.StartSimulation();
        var runtime = wb.Simulation.RunningWorld!;
        runtime.Rename(child, "运行成员");
        runtime.SetOrganizationParent(child, null);
        runtime.SetTransform(child, new Transform(new Vector3(-.5f, 0, .5f), Quaternion.Identity, Vector3.One));
        var node = Assert.Single(wb.CaptureViewportEntityOverlay(Matrix4x4.Identity, 800, 600), n => n.Id == child);
        Assert.Equal("运行成员", node.Name); Assert.Null(node.Parent);
        Assert.Equal(new Vector2(200, 300), node.Center);
        runtime.SetVisible(child, false);
        Assert.DoesNotContain(wb.CaptureViewportEntityOverlay(Matrix4x4.Identity, 800, 600), n => n.Id == child);
        wb.StopSimulation();
        node = Assert.Single(wb.CaptureViewportEntityOverlay(Matrix4x4.Identity, 800, 600), n => n.Id == child);
        Assert.Equal("组员", node.Name); Assert.Equal(parent, node.Parent);
        Assert.Equal(new Vector2(600, 300), node.Center);
    }
    [Fact]
    public void RuntimePickingUsesRuntimeVisibilityAndPosition()
    {
        var wb = new Workbench(use3D: true);
        var package = XysPackage.Parse("""
            {"format":"XYS","version":"0.2.0","types":[],"properties":[],"components":[],"templates":[
            {"id":"tpl.item","name":"成员","components":[]}]}
            """);
        Guid id = wb.Scene.DeployXys(package, "tpl.item", default).Instances[0].Guid;
        wb.Scene.Select(id);
        wb.StartSimulation();
        var runtime = wb.Simulation.RunningWorld!;
        runtime.SetTransform(id, new Transform(new Vector3(5, 0, 0), Quaternion.Identity, Vector3.One));
        var projection = wb.ActiveCamera!.ViewProjection(800, 600);
        var node = Assert.Single(wb.CaptureViewportEntityOverlay(projection, 800, 600), n => n.Id == id);
        int x = (int)MathF.Round(node.Center.X), y = (int)MathF.Round(node.Center.Y);
        Assert.Equal(id, wb.PickRuntimeEntity(x, y, 800, 600));
        runtime.SetVisible(id, false);
        Assert.NotEqual(id, wb.PickRuntimeEntity(x, y, 800, 600));
        Assert.True(wb.World.Find(id)!.IsVisible);
        Assert.Equal(Vector3.Zero, wb.World.Find(id)!.Transform.Position);
        wb.StopSimulation();
        Assert.Equal(id, wb.Scene.SelectedId);
    }
}