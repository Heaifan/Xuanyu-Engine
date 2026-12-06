using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02BR02F02AssetNames
{
    [Fact]
    public void FileRenameUpdatesJsonAndLoadedNameWithoutLosingDirtyProperties()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = doc.AddObject(), prop = doc.AddProperty(id);
        string path = assets.Save(id, "Original"); Guid asset = resources.ReadIdentity(path)!.Value;
        Assert.Equal("Original", doc.Get(id).Name);
        doc.SetValue(id, prop, "42");
        string renamed = resources.Rename(path, "NewName");
        Assert.Equal("NewName", XylExperimentJson.DeserializeObject(File.ReadAllText(renamed)).Name);
        Assert.True(assets.Reconcile()); Assert.Equal("NewName", doc.Get(id).Name);
        Assert.Equal(42d, doc.GetProperty(id, prop).Value.AsNumber()); Assert.False(assets.IsSaved(doc.Get(id)));
        Assert.Equal(renamed, assets.Save(id)); Assert.Equal(asset, resources.ReadIdentity(renamed));
        Assert.Equal(id, resources.OpenXylObject(renamed).Object.Id);
        Assert.Equal(prop, resources.OpenXylObject(renamed).Object.Properties.Single().Id);
        Assert.False(File.Exists(path)); Assert.True(assets.IsSaved(doc.Get(id)));
    }

    [Fact]
    public void EditorRenameOnSaveMovesFileAndKeepsIdentity()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = doc.AddObject(), prop = doc.AddProperty(id);
        string path = assets.Save(id, "First"); Guid asset = resources.ReadIdentity(path)!.Value;
        doc.Rename(id, "Second"); Assert.True(File.Exists(path));
        string next = assets.Save(id);
        Assert.Equal("Second.xylobj", Path.GetFileName(next)); Assert.False(File.Exists(path));
        Assert.Equal(asset, resources.ReadIdentity(next));
        var actual = XylExperimentJson.DeserializeObject(File.ReadAllText(next));
        Assert.Equal("Second", actual.Name); Assert.Equal(id, actual.Id); Assert.Equal(prop, actual.Properties.Single().Id);
        var other = doc.AddObject(); string occupied = assets.Save(other, "Occupied");
        doc.Rename(id, "Occupied"); Assert.Throws<IOException>(() => assets.Save(id));
        Assert.True(File.Exists(next)); Assert.True(File.Exists(occupied)); Assert.Equal(asset, resources.ReadIdentity(next));
        Assert.False(assets.IsSaved(doc.Get(id)));
    }

    [Fact]
    public void LegacyNameMismatchIsNormalizedOnOpenAndSave()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = doc.AddObject(); string path = assets.Save(id, "VisibleName");
        var old = doc.Get(id) with { Name = "OldInternalName" };
        File.WriteAllText(path, XylExperimentJson.SerializeObject(old)); assets.Unload(id);
        Assert.Equal(id, assets.Open(path)); Assert.Equal("VisibleName", doc.Get(id).Name);
        Assert.Equal(path, assets.Save(id));
        Assert.Equal("VisibleName", XylExperimentJson.DeserializeObject(File.ReadAllText(path)).Name);
    }
    [Fact]
    public void ReopenRenamedAndMovedAssetKeepsLoadedDirtyValues()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = doc.AddObject(), property = doc.AddProperty(id);
        string path = assets.Save(id, "Before"); Guid asset = resources.ReadIdentity(path)!.Value;
        string renamed = resources.Rename(path, "After");
        string moved = resources.Move(renamed, resources.CreateDirectory(temp.Root, "Moved"));
        doc.SetValue(id, property, "37");
        Assert.Equal(id, assets.Open(moved)); Assert.Single(doc.Objects);
        Assert.Equal("After", doc.Get(id).Name); Assert.Equal(37d, doc.GetProperty(id, property).Value.AsNumber());
        Assert.Equal(asset, assets.AssetId(id)); Assert.Equal(moved, assets.Save(id));
        Assert.Equal(37d, resources.OpenXylObject(moved).Object.Properties.Single().Value.AsNumber());
    }
}