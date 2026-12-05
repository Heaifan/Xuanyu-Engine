using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02B02BR02 : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"XYA-R02-{Guid.NewGuid():N}");
    private static XysPackage Package() => XysPackage.Parse("""
        {"format":"XYS","version":"0.2.0","types":[],"properties":[{"id":"property.n","name":"数值","type":"Int32","default":1}],
        "components":[{"id":"cmp.data","name":"数据","properties":[{"ref":"property.n"}]}],"templates":[
        {"id":"tpl.item","name":"物件","components":[{"ref":"cmp.data"}]},
        {"id":"tpl.group","name":"容器","components":[],"members":[{"id":"a","name":"甲","template":"tpl.item"},{"id":"b","name":"乙","template":"tpl.item"}]}]}
        """);

    [Fact]
    public void CloseAndReopenRestoresActiveSceneAndActualValues()
    {
        var wb = new Workbench();
        var project = wb.CreateProject(_root, "甲", r => r.AppendStarterResources(null));
        var deployment = wb.Scene.DeployXys(Package(), "tpl.group", SpatialPosition.FromLocal(10, 20, 0));
        Guid parent = deployment.Instances[0].Guid, child = deployment.Instances[1].Guid;
        wb.World.SetXysValue(child, "cmp.data", "property.n", 99);
        wb.Scene.Rename(child, "修改后"); wb.Scene.SetVisible(child, false);
        string path = Path.Combine(_root, "World", "Experiment.xyscene");
        wb.SaveProjectSceneAs(path);
        Guid scene = wb.ActiveSceneId!.Value;
        wb.World.SetXysValue(child, "cmp.data", "property.n", 123);
        wb.CloseProject(); Assert.Empty(wb.World.Entities);
        var reopened = new Workbench(); reopened.OpenProject(project.RootPath);
        Assert.Equal(scene, reopened.ActiveSceneId); Assert.Equal(path, reopened.ActiveScenePath);
        Assert.Equal(parent, reopened.World.GetOrganizationParent(child));
        Assert.Equal("修改后", reopened.World.Find(child)!.Name); Assert.False(reopened.World.Find(child)!.IsVisible);
        Assert.Equal(123, reopened.World.GetXysValue<int>(child, "cmp.data", "property.n"));
        Assert.Equal(SpatialPosition.FromLocal(10, 20, 0), reopened.World.Find(child)!.Transform.Spatial);
    }

    [Fact]
    public void RenameAndMoveKeepActiveIdentityAndSwitchSavesOldScene()
    {
        var wb = new Workbench(); wb.CreateProject(_root, "甲", r => r.AppendStarterResources(null));
        string first = wb.ActiveScenePath!; Guid id = wb.ActiveSceneId!.Value;
        var resources = wb.Project.Resources!;
        var item = wb.Scene.CreateLogicEntity();
        string other = Path.Combine(_root, "World", "Other.xyscene");
        wb.SaveProjectSceneAs(other);
        wb.OpenProjectScene(first);
        Assert.Null(wb.World.Find(item.Id));
        Assert.Equal(id, wb.ActiveSceneId);
        string moved = resources.Rename(first, "Moved.xyscene");
        var second = wb.Scene.CreateLogicEntity();
        Assert.Throws<InvalidOperationException>(() => resources.Delete(moved));
        wb.OpenProjectScene(other); Assert.NotNull(wb.World.Find(item.Id)); Assert.Null(wb.World.Find(second.Id));
        wb.OpenProjectScene(moved); Assert.NotNull(wb.World.Find(second.Id)); Assert.Equal(id, wb.ActiveSceneId);
        Assert.False(File.Exists(first));
    }

    [Fact]
    public void ProjectIsolationAndMissingActiveFileDoNotOverwriteOtherProjects()
    {
        var wb = new Workbench(); var a = wb.CreateProject(Path.Combine(_root,"A"), "甲", r => r.AppendStarterResources(null));
        var item = wb.Scene.CreateLogicEntity(); string path = wb.ActiveScenePath!; wb.CloseProject();
        var b = wb.CreateProject(Path.Combine(_root,"B"), "乙", r => r.AppendStarterResources(null));
        Assert.Null(wb.World.Find(item.Id)); Assert.Equal(wb.Project.Resources!.Graphics, wb.Scene.ManagedAssetLibrary);
        wb.CloseProject(); wb.OpenProject(a.RootPath); Assert.NotNull(wb.World.Find(item.Id));
        File.Delete(path); Assert.Throws<InvalidDataException>(() => wb.CloseProject());
        Assert.Equal(a.Manifest.Id, wb.Project.Current!.Manifest.Id); Assert.NotNull(wb.World.Find(item.Id));
        Assert.False(File.Exists(path)); Assert.True(File.Exists(b.ManifestPath));
    }

    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }
}