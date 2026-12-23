using System.Text.Json;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02BR03History
{
    [Fact]
    public void GuiAndJsonEditsShareHistoryAndInvalidDraftDoesNotCommit()
    {
        var doc = new XylObjectEditDocument(); Guid id = doc.AddObject(), p = doc.AddProperty(id);
        doc.ClearHistory(); doc.SetValue(id, p, "5"); string accepted = doc.Source;
        doc.ApplySource(accepted.Replace("\"value\": 5", "\"value\": 8"));
        Assert.Equal(8d, doc.GetProperty(id, p).Value.AsNumber());
        Assert.ThrowsAny<JsonException>(() => doc.ApplySource("{"));
        Assert.True(doc.Undo()); Assert.Equal(5d, doc.GetProperty(id, p).Value.AsNumber());
        Assert.True(doc.Undo()); Assert.Equal(0d, doc.GetProperty(id, p).Value.AsNumber());
        Assert.False(doc.CanUndo); Assert.True(doc.Redo()); Assert.True(doc.Redo());
        Assert.Equal(8d, doc.GetProperty(id, p).Value.AsNumber());
        doc.Undo(); doc.SetValue(id, p, "12"); Assert.False(doc.CanRedo);
    }
    [Fact]
    public void DurableAssetOperationsClearHistoryWithoutRecreatingDeletedFile()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "History"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = doc.AddObject(), p = doc.AddProperty(id); string path = assets.Save(id);
        Assert.False(doc.CanUndo); doc.SetValue(id, p, "4"); Assert.True(doc.CanUndo);
        resources.Delete(path); Assert.True(assets.Reconcile()); Assert.False(doc.CanUndo);
        Assert.Empty(doc.Objects); Assert.False(File.Exists(path));
    }
    [Fact]
    public void SavingLinkedObjectPreservesUndoAndRedoOnDisk()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "History"); var resources = context.Resources!;
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = doc.AddObject(), p = doc.AddProperty(id); string path = assets.Save(id);
        Guid identity = assets.AssetId(id)!.Value;
        doc.SetValue(id, p, "5"); assets.Save(id);
        doc.SetValue(id, p, "8"); assets.Save(id);
        Assert.True(doc.Undo()); assets.Save(id);
        Assert.Equal(5d, resources.OpenXylObject(path).Object.Properties.Single().Value.AsNumber());
        Assert.True(doc.Redo()); assets.Save(id);
        Assert.Equal(8d, resources.OpenXylObject(path).Object.Properties.Single().Value.AsNumber());
        Assert.Equal(identity, resources.ReadIdentity(path));
    }
}