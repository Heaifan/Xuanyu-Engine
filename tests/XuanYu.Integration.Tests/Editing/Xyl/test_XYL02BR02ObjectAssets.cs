using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02BR02ObjectAssets
{
    [Fact]
    public void SaveMoveReopenAndUpdateKeepBothIdentities()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        var id = doc.AddObject(); var property = doc.AddProperty(id); doc.SetValue(id, property, "12.5");
        string path = assets.Save(id, "First"); Guid assetId = resources.ReadIdentity(path)!.Value;
        Assert.Equal(assetId, assets.AssetId(id)); Assert.True(assets.IsSaved(doc.Get(id)));
        string moved = resources.Move(path, resources.CreateDirectory(temp.Root, "Other"), "Renamed.xylobj");
        Assert.Contains(moved, ProjectWorkspaceScope.VisiblePaths(resources.RefreshCatalog(), ProjectResourceScope.Simulation));
        doc.SetValue(id, property, "20"); Assert.False(assets.IsSaved(doc.Get(id)));
        Assert.Equal(moved, assets.Save(id)); Assert.Equal(assetId, resources.ReadIdentity(moved));
        context.Close(); context.Open(temp.Root);
        var reopened = new XylObjectEditDocument(); var next = new XylObjectAssets(context.Resources!, reopened);
        Assert.Equal(id, next.Open(moved)); Assert.Equal(property, reopened.Get(id).Properties.Single().Id);
        Assert.Equal(20d, reopened.GetProperty(id, property).Value.AsNumber());
        Assert.Equal(assetId, next.AssetId(id)); Assert.True(next.IsSaved(reopened.Get(id)));
    }

    [Fact]
    public void SaveAsCreatesIndependentObjectAndOpeningAgainKeepsEdits()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        var id = doc.AddObject(); var property = doc.AddProperty(id);
        string first = assets.Save(id, "First");
        var copy = assets.SaveAs(id, "Second");
        Assert.NotEqual(id, copy.ObjectId); Assert.NotEqual(property, doc.Get(copy.ObjectId).Properties.Single().Id);
        Assert.NotEqual(resources.ReadIdentity(first), resources.ReadIdentity(copy.Path));
        doc.SetValue(id, property, "42"); Assert.Equal(id, assets.Open(first));
        Assert.Equal(42d, doc.GetProperty(id, property).Value.AsNumber());
        Assert.Equal(0d, doc.Get(copy.ObjectId).Properties.Single().Value.AsNumber());
        Assert.Equal(0d, resources.OpenXylObject(first).Object.Properties.Single().Value.AsNumber());
    }

    [Fact]
    public void RemovedAssetIsNotRecreatedAndOtherProjectCannotOpenIt()
    {
        using var first = new TestAssetProject(); using var second = new TestAssetProject();
        var context = new ProjectContext(); context.Create(first.Root, "First");
        var resources = context.Resources!; var doc = new XylObjectEditDocument();
        var assets = new XylObjectAssets(resources, doc); var id = doc.AddObject();
        string path = assets.Save(id); Guid assetId = resources.ReadIdentity(path)!.Value;
        context.Close(); context.Create(second.Root, "Second");
        Assert.Empty(context.Resources!.XylObjectFiles());
        Assert.Throws<ArgumentException>(() => context.Resources!.OpenXylObject(path));
        Assert.Throws<InvalidOperationException>(() => context.Resources!.UpdateXylObject(assetId, doc.Get(id)));
        context.Close(); context.Open(first.Root); resources = context.Resources!;
        resources.Delete(path); Assert.False(File.Exists(path));
        Assert.Throws<InvalidOperationException>(() => resources.UpdateXylObject(assetId, doc.Get(id)));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void InvalidObjectAssetCannotReplaceLoadedData()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = doc.AddObject(); string path = assets.Save(id);
        File.WriteAllText(path, "{");
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => assets.Open(path));
        Assert.Equal(id, Assert.Single(doc.Objects).Id);
    }
}