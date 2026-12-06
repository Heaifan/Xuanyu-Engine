using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02BR02F01AssetLifecycle
{
    [Fact]
    public void RenameWithoutExtensionPreservesAssetAndCanSaveAfterMove()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = doc.AddObject(), property = doc.AddProperty(id);
        string path = assets.Save(id, "First"); Guid asset = resources.ReadIdentity(path)!.Value;
        string renamed = resources.Rename(path, "Renamed");
        Assert.Equal("Renamed.xylobj", Path.GetFileName(renamed));
        Assert.Equal(asset, resources.ReadIdentity(renamed)); Assert.False(File.Exists(path));
        Assert.Throws<ArgumentException>(() => resources.Rename(renamed, "Renamed.txt"));
        string moved = resources.Move(renamed, resources.CreateDirectory(temp.Root, "Other"));
        doc.SetValue(id, property, "10"); Assert.Equal(moved, assets.Save(id));
        Assert.Equal(asset, resources.ReadIdentity(moved));
        Assert.Equal(10d, resources.OpenXylObject(moved).Object.Properties.Single().Value.AsNumber());
    }

    [Fact]
    public void UnloadKeepsFileAndReopenReadsSavedValues()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = doc.AddObject(), property = doc.AddProperty(id);
        doc.SetValue(id, property, "7"); string path = assets.Save(id);
        Guid identity = resources.ReadIdentity(path)!.Value;
        string original = File.ReadAllText(path);
        doc.SetValue(id, property, "9"); assets.Unload(id);
        Assert.Empty(doc.Objects); Assert.False(assets.IsLinked(id));
        Assert.Equal(original, File.ReadAllText(path)); Assert.Equal(identity, resources.ReadIdentity(path));
        Assert.Equal(id, assets.Open(path)); Assert.Equal(7d, doc.GetProperty(id, property).Value.AsNumber());
        Assert.True(assets.IsSaved(doc.Get(id)));
    }
}