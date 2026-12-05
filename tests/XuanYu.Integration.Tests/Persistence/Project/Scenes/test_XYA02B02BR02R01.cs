using XuanYu.Editor.Pages;
using XuanYu.Editor.Preview.Persistence;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02B02BR02R01 : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"XYA-R02R01-{Guid.NewGuid():N}");
    private (string Path, Guid Entity) CreateScene(string name)
    {
        var wb = new Workbench();
        wb.CreateProject(Path.Combine(_root, name), name, r => r.AppendStarterResources(null));
        var item = wb.Scene.CreateLogicEntity();
        string folder = Path.Combine(wb.Project.Current!.RootPath, "World", "Nested");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "Target.xyscene");
        wb.SaveProjectSceneAs(path); wb.CloseProject();
        return (path, item.Id);
    }

    [Fact]
    public void DirectSceneOpenBindsProjectAndLoadsOnlyTargetThenRestoresEdits()
    {
        var target = CreateScene("A");
        var wb = new Workbench(PageId.Project); int restores = 0;
        wb.Scene.Restored += () => restores++;
        wb.OpenProjectScene(target.Path);
        Assert.Equal(1, restores); Assert.Equal(PageId.World, wb.CurrentId);
        Assert.Equal(Path.Combine(_root, "A"), wb.Project.Current!.RootPath);
        Assert.Equal(target.Path, wb.ActiveScenePath);
        Assert.Same(wb.Project.Resources!.Graphics, wb.Scene.ManagedAssetLibrary);
        Assert.NotNull(wb.World.Find(target.Entity));
        wb.Scene.Rename(target.Entity, "已修改"); Assert.True(wb.ProjectSceneDirty);
        wb.CloseProject(); Assert.Equal(PageId.Project, wb.CurrentId);
        wb.OpenProject(Path.Combine(_root, "A"));
        Assert.Equal(target.Path, wb.ActiveScenePath);
        Assert.Equal("已修改", wb.World.Find(target.Entity)!.Name);
        Assert.False(wb.ProjectSceneDirty);
    }

    [Fact]
    public void CrossProjectSceneOpenSavesPreviousAndKeepsProjectsSeparate()
    {
        var a = CreateScene("A"); var b = CreateScene("B"); var wb = new Workbench();
        wb.OpenProjectScene(a.Path); wb.Scene.Rename(a.Entity, "A 修改");
        wb.OpenProjectScene(b.Path);
        Assert.Equal(b.Path, wb.ActiveScenePath); Assert.Null(wb.World.Find(a.Entity));
        Assert.NotNull(wb.World.Find(b.Entity));
        wb.OpenProjectScene(a.Path);
        Assert.Equal("A 修改", wb.World.Find(a.Entity)!.Name); Assert.Null(wb.World.Find(b.Entity));
    }

    [Fact]
    public void MissingCurrentScenePreventsCrossProjectSwitch()
    {
        var a = CreateScene("A"); var b = CreateScene("B"); var wb = new Workbench();
        wb.OpenProjectScene(a.Path); File.Delete(a.Path);
        Assert.Throws<InvalidDataException>(() => wb.OpenProjectScene(b.Path));
        Assert.Equal(Path.Combine(_root, "A"), wb.Project.Current!.RootPath);
        Assert.NotNull(wb.World.Find(a.Entity)); Assert.Null(wb.World.Find(b.Entity));
    }

    [Fact]
    public void ExternalSceneIsRejectedWithoutChangingCurrentProject()
    {
        var a = CreateScene("A"); var wb = new Workbench(); wb.OpenProjectScene(a.Path);
        string outside = Path.Combine(_root, "Outside.xyscene");
        SceneFile.Save(wb.Scene, outside);
        Assert.Throws<InvalidOperationException>(() => wb.OpenProjectScene(outside));
        Assert.Equal(a.Path, wb.ActiveScenePath); Assert.NotNull(wb.World.Find(a.Entity));
    }

    [Fact]
    public void DesktopNavigationRequiresProjectExceptStartupTools()
    {
        var wb = new Workbench(PageId.Project) { RequireProjectForWorkspace = true };
        foreach (var page in new[] { PageId.World, PageId.Terrain, PageId.Simulation })
        { wb.SwitchTo(page); Assert.Equal(PageId.Project, wb.CurrentId); }
        wb.SwitchTo(PageId.Tools); Assert.Equal(PageId.Tools, wb.CurrentId);
        var target = CreateScene("A"); wb.OpenProjectScene(target.Path);
        Assert.Equal(PageId.World, wb.CurrentId);
        wb.SwitchTo(PageId.Terrain); Assert.Equal(PageId.Terrain, wb.CurrentId);
        wb.CloseProject(); Assert.Equal(PageId.Project, wb.CurrentId);
    }

    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }
}