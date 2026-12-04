using XuanYu.Editor.Pages;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02B03Isolation
{
    [Fact]
    public void PreviewSceneAndWorkbenchUseIndependentAssetRoots()
    {
        using var a = new TestAssetProject(); using var b = new TestAssetProject();
        var first = new PreviewScene(a.Root).ManagedAssetLibrary;
        var second = new Workbench(managedAssetProjectRoot: b.Root).Scene.ManagedAssetLibrary;
        Assert.Equal(VectorAssetLibrary.ForProject(a.Root).DirectoryPath, first.DirectoryPath);
        Assert.Equal(VectorAssetLibrary.ForProject(b.Root).DirectoryPath, second.DirectoryPath);
        var doc = new XyvDocument(); doc.ApplySource("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10'><rect width='10' height='10'/></svg>");
        string one = first.Save("Icon", doc), two = second.Save("Icon", doc);
        var id = first.GetOrCreateId(one); var other = second.GetOrCreateId(two);
        Assert.NotEqual(id, other); Assert.Null(second.Find(id)); Assert.Null(first.Find(other));
        Assert.Equal(one, first.Find(id)); Assert.Equal(two, second.Find(other));
    }

    [Fact]
    public void TerrainWorkbenchPreservesExplicitAssetRoot()
    {
        using var project = new TestAssetProject();
        var workbench = new Workbench(use3D: true, managedAssetProjectRoot: project.Root);
        Assert.Equal(VectorAssetLibrary.ForProject(project.Root).DirectoryPath, workbench.Scene.ManagedAssetLibrary.DirectoryPath);
    }
}