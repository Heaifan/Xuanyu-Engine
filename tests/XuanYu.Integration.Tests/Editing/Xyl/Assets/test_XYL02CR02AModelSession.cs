using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02AModelSession
{
    [Fact]
    public void SaveReopenAndUpdateThroughRealProjectResources()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var session = new XylModelEditSession(); Assert.False(session.IsDirty);
        session.New(XylEditDocument.Decay()); Assert.True(session.IsDirty);
        string file = session.Save(resources, "Decay"); Guid id = session.AssetId!.Value;
        Assert.False(session.IsDirty); Assert.Equal(id, resources.ReadIdentity(file));
        session.Document.ApplyDefinition(new("Updated", [], [new("y", "42")]));
        Assert.True(session.IsDirty); Assert.Equal(file, session.Save(resources));
        context.Close(); context.Open(temp.Root);
        var restored = new XylModelEditSession(); restored.Open(context.Resources!, file);
        Assert.Equal(id, restored.AssetId); Assert.False(restored.IsDirty);
        Assert.False(restored.Document.Undo());
        Assert.Equal(42d, restored.Document.Model.Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void SaveAsAndMoveKeepIndependentAssets()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var session = new XylModelEditSession(); string first = session.Save(resources, "First");
        Guid firstId = session.AssetId!.Value;
        session.Document.ApplyDefinition(new("Copy", [], [new("y", "7")]));
        string copy = session.Save(resources, "Copy"); Guid copyId = session.AssetId!.Value;
        Assert.NotEqual(firstId, copyId);
        string moved = resources.Rename(copy, "Moved.xylmodel");
        Assert.Equal(moved, session.Save(resources)); Assert.Equal(copyId, resources.ReadIdentity(moved));
        Assert.Equal(0d, resources.OpenXylModel(first).Model.Evaluate()["y"].AsNumber());
        Assert.Equal(7d, resources.OpenXylModel(moved).Model.Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void FailedOpenOrSaveDoesNotReplaceCurrentDocument()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var session = new XylModelEditSession(); string path = session.Save(resources, "First");
        var id = session.AssetId; session.Document.ApplyDefinition(new("Draft", [], [new("y", "3")]));
        string invalid = resources.CreateXylModel("Invalid", XylEditDocument.Blank()); File.WriteAllText(invalid, "{");
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => session.Open(resources, invalid));
        Assert.Equal(id, session.AssetId); Assert.True(session.IsDirty);
        Assert.Equal(3d, session.Document.Model.Evaluate()["y"].AsNumber());
        resources.Delete(invalid); resources.Delete(path);
        Assert.Throws<InvalidOperationException>(() => session.Save(resources));
        Assert.False(File.Exists(path)); Assert.True(session.IsDirty);
    }
}