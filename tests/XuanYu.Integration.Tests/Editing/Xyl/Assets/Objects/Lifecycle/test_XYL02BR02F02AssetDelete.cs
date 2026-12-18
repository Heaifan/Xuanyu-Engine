using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02BR02F02AssetDelete
{
    [Fact]
    public void ReconcileRemovesDeletedLoadedAssetAndKeepsOtherObjects()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid first = doc.AddObject(), second = doc.AddObject(), draft = doc.AddObject();
        string firstPath = assets.Save(first, "First"), secondPath = assets.Save(second, "Second");
        resources.Delete(firstPath); Assert.True(assets.Reconcile());
        Assert.False(assets.IsLinked(first)); Assert.DoesNotContain(doc.Objects, o => o.Id == first);
        Assert.Contains(doc.Objects, o => o.Id == draft); Assert.True(assets.IsSaved(doc.Get(second)));
        Assert.False(File.Exists(firstPath)); Assert.True(File.Exists(secondPath)); Assert.False(assets.Reconcile());
        assets.Unload(second); Assert.True(File.Exists(secondPath)); Assert.Equal(second, assets.Open(secondPath));
    }

    [Fact]
    public void DeleteFolderRemovesAllItsLoadedAssets()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid first = doc.AddObject(), second = doc.AddObject();
        string firstPath = assets.Save(first, "First"); assets.Save(second, "Second");
        resources.Delete(Path.GetDirectoryName(firstPath)!);
        Assert.True(assets.Reconcile()); Assert.Empty(doc.Objects);
        Assert.False(assets.IsLinked(first)); Assert.False(assets.IsLinked(second));
        Assert.Empty(resources.XylObjectFiles());
    }
}