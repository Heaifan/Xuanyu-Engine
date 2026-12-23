using XuanYu.Editor.Xys;
using XuanYu.World.Xys;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYS030AssetEditDocument
{
    private const string Source = """
        {"format":"XYS","version":"0.3.0","kind":"component","definition":{"id":"cmp.health","name":"生命","properties":[{"ref":"11111111-1111-4111-8111-111111111111"}]}}
        """;
    private static XysAssetEditDocument Create() => new(XysAssetDocument.Parse(Source));
    private static string Name(XysAssetEditDocument doc) => doc.Asset.Definition.GetProperty("name").GetString()!;

    [Fact]
    public void EditPreservesReferenceAndIdentity()
    {
        var doc = Create();
        Assert.False(doc.IsDirty);
        Assert.False(doc.ApplySource(Source));
        Assert.False(doc.CanUndo);
        Assert.True(doc.Edit(definition => definition["name"] = "修改"));
        Assert.Equal("修改", Name(doc));
        Assert.Equal("cmp.health", doc.Asset.Id);
        Assert.Equal("11111111-1111-4111-8111-111111111111",
            doc.Asset.Definition.GetProperty("properties")[0].GetProperty("ref").GetString());
        Assert.True(doc.IsDirty);
        Assert.Equal("修改", XysAssetDocument.Parse(doc.Source).Definition.GetProperty("name").GetString());
    }

    [Fact]
    public void HistoryTracksSavedContent()
    {
        var doc = Create();
        Assert.False(doc.Undo());
        doc.Edit(d => d["name"] = "修改");
        doc.MarkSaved();
        Assert.False(doc.IsDirty);
        Assert.True(doc.Undo());
        Assert.Equal("生命", Name(doc));
        Assert.True(doc.IsDirty);
        Assert.True(doc.Redo());
        Assert.False(doc.IsDirty);
        Assert.True(doc.Undo());
        doc.Edit(d => d["name"] = "分支");
        Assert.False(doc.CanRedo);
        Assert.True(doc.IsDirty);
    }

    [Fact]
    public void RejectedEditsPreserveContentAndHistory()
    {
        var doc = Create();
        doc.Edit(d => d["name"] = "修改");
        doc.Undo();
        Assert.Throws<InvalidDataException>(() => doc.ApplySource("{"));
        Assert.Throws<InvalidOperationException>(() => doc.Edit(d => d["id"] = "cmp.other"));
        Assert.Throws<InvalidOperationException>(() => doc.ApplySource(Source.Replace("component", "template").Replace("cmp.health", "tpl.health")));
        Assert.Equal("生命", Name(doc));
        Assert.False(doc.IsDirty);
        Assert.False(doc.CanUndo);
        Assert.True(doc.Redo());
        Assert.Equal("修改", Name(doc));
    }
}