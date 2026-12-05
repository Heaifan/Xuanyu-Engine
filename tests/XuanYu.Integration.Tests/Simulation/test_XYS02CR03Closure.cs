using System.Security.Cryptography;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xys;
using XuanYu.Editor.Xyv;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYS02CR03Closure
{
    private const string Component = "cmp.data", Field = "property.n";
    private const string Source = """
        {"format":"XYS","version":"0.2.0","types":[],"properties":[
        {"id":"property.n","name":"数值","type":"Int32","default":2}],
        "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.n"}]}],
        "templates":[{"id":"tpl.item","name":"成员","components":[{"ref":"cmp.data"}],
        "representation":{"asset":"__ASSET__","sizeMode":"pixels","size":32}},
        {"id":"tpl.group","name":"组合","components":[],"members":[
        {"id":"a","name":"甲","template":"tpl.item"},{"id":"b","name":"乙","template":"tpl.item"}]}]}
        """;

    [Fact]
    public void ProjectResourcesAndRuntimeCompleteTheContentLifecycle()
    {
        using var temp = new TestAssetProject();
        var wb = new Workbench();
        string root = wb.CreateProject(Path.Combine(temp.Root, "A"), "A", r => r.AppendStarterResources(null)).RootPath;
        var resources = wb.Project.Resources!;
        var svg = new XyvDocument();
        svg.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10'><rect width='10' height='10'/></svg>");
        string graphic = resources.Graphics.SaveTyped(VectorAssetLibrary.Elements, "Icon", svg);
        Guid asset = resources.Graphics.GetOrCreateId(graphic);
        var definition = new XysEditDocument(); definition.Open(Source.Replace("__ASSET__", asset.ToString("D")));
        string packagePath = resources.CreateEntityPackage("Closure", definition);
        var ids = wb.Scene.DeployXys(resources.ReadEntityPackage(packagePath), "tpl.group", default).Instances;
        Guid parent = ids[0].Guid, a = ids[1].Guid, b = ids[2].Guid;
        var component = Assert.Single(wb.World.GetXysComponents(a));
        Assert.Null(wb.Scene.EditXysField(a, component, component.Fields[Field], "7"));
        wb.Scene.Select(b); wb.SaveProjectScene();
        string scenePath = wb.ActiveScenePath!;
        string svgHash = Hash(graphic), packageHash = Hash(packagePath), sceneHash = Hash(scenePath);
        Assert.False(wb.ProjectSceneDirty);
        wb.StartSimulation(); var runtime = Assert.IsType<WorldScene>(wb.Simulation.RunningWorld);
        Assert.Equal(new[] { a, b }.OrderBy(id => id), runtime.QueryXysEntities(Component).OrderBy(id => id));
        Assert.Equal(9, Total(runtime));
        Assert.Equal(parent, runtime.GetOrganizationParent(a));
        wb.SelectRuntimeEntity(a); Assert.Equal(a, wb.RuntimeSelectedId);
        runtime.SetXysValue(a, Component, Field, 100);
        runtime.SetOrganizationParent(a, b); runtime.Rename(a, "运行成员");
        runtime.SetVisible(b, false);
        Assert.Equal(102, Total(runtime)); Assert.Equal(9, Total(wb.World));
        Assert.Equal(parent, wb.World.GetOrganizationParent(a));
        Assert.Equal("甲", wb.World.Find(a)!.Name); Assert.True(wb.World.Find(b)!.IsVisible);
        for (int i = 0; i < 30; i++) wb.AdvanceSimulationTick();
        Assert.Equal(1d, wb.Simulation.ElapsedSeconds);
        Assert.Throws<InvalidOperationException>(() => wb.SaveProjectScene());
        Assert.Throws<InvalidOperationException>(() => wb.CloseProject());
        Assert.Equal(sceneHash, Hash(scenePath)); Assert.False(wb.ProjectSceneDirty);
        wb.StopSimulation(); Assert.Null(wb.Simulation.RunningWorld); Assert.Null(wb.RuntimeSelectedId);
        Assert.Equal(b, wb.Scene.SelectedId); Assert.Equal(9, Total(wb.World));
        wb.CloseProject();
        wb.CreateProject(Path.Combine(temp.Root, "B"), "B", r => r.AppendStarterResources(null));
        Assert.Null(wb.World.Find(a)); Assert.Null(wb.Scene.ManagedAssetLibrary.Find(asset));
        wb.CloseProject(); wb.OpenProject(root);
        Assert.Equal(scenePath, wb.ActiveScenePath);
        Assert.Equal(7, wb.World.GetXysValue<int>(a, Component, Field));
        Assert.Equal(2, wb.World.GetXysValue<int>(b, Component, Field));
        Assert.Equal(parent, wb.World.GetOrganizationParent(a)); Assert.Equal(parent, wb.World.GetOrganizationParent(b));
        Assert.Equal("甲", wb.World.Find(a)!.Name); Assert.True(wb.World.Find(b)!.IsVisible);
        Assert.Equal(EntityRepresentationKind.Symbol, wb.Scene.GetRepresentation(a));
        Assert.Equal(asset, wb.Scene.ManagedAssetLibrary.GetOrCreateId(wb.Scene.GetSymbolAsset(a)!.SourcePath));
        Assert.Same(wb.Scene.GetActiveMesh(a), wb.Scene.GetActiveMesh(b));
        wb.StartSimulation(); var restarted = Assert.IsType<WorldScene>(wb.Simulation.RunningWorld);
        Assert.NotSame(runtime, restarted); Assert.Equal(9, Total(restarted));
        Assert.Equal(parent, restarted.GetOrganizationParent(a)); Assert.Equal(0L, wb.Simulation.TickCount);
        wb.StopSimulation(); wb.CloseProject();
        Assert.Equal(svgHash, Hash(graphic)); Assert.Equal(packageHash, Hash(packagePath));
    }

    private static int Total(WorldScene world) => world.QueryXysEntities(Component)
        .Sum(id => world.GetXysValue<int>(id, Component, Field));

    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
}