using Xunit;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.World.Tests;

public sealed class test_XYL01R03A01Document
{
    [Fact]
    public void FormAndJsonShareCompiledModelAndHistory()
    {
        var doc = new XylEditDocument();
        Assert.True(doc.ApplyDefinition(XylEditDocument.Decay()));
        Assert.Equal(22.313016014842983, doc.Model.Evaluate()["y"].AsNumber(), 10);
        string source = doc.Source;
        Assert.False(doc.ApplySource(source));
        Assert.True(doc.ApplySource(source.Replace("a * exp(-k * t)", "a + t")));
        Assert.Equal(105d, doc.Model.Evaluate()["y"].AsNumber());
        Assert.True(doc.Undo()); Assert.Equal(source, doc.Source);
        Assert.True(doc.Redo()); Assert.Equal(105d, doc.Model.Evaluate()["y"].AsNumber());
    }
    [Fact]
    public void InvalidDraftLeavesModelAndHistoryIntact()
    {
        var doc = new XylEditDocument();
        Assert.True(doc.ApplyDefinition(XylEditDocument.Decay()));
        var previous = doc.Model;
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => doc.ApplySource("{"));
        Assert.Throws<XylModelException>(() => doc.ApplyDefinition(previous.Definition with { Outputs = [] }));
        Assert.Same(previous, doc.Model);
        Assert.True(doc.Undo()); Assert.Equal("新建数学模型", doc.Model.Definition.Name);
        Assert.False(doc.Undo()); Assert.True(doc.Redo()); Assert.Same(previous, doc.Model);
    }
    [Fact]
    public void BooleanOutputAndParameterRoundTrip()
    {
        var doc = new XylEditDocument();
        var model = new XylModelDefinition("开关", [new("enabled", XylValue.FromBoolean(true))],
            [new("result", "enabled", true)]);
        Assert.True(doc.ApplyDefinition(model));
        var second = new XylEditDocument(); Assert.True(second.ApplySource(doc.Source));
        Assert.True(second.Model.Evaluate()["result"].AsBoolean());
        Assert.True(second.Model.Definition.Parameters[0].DefaultValue.IsBoolean);
    }
    [Fact]
    public void NewEditAfterUndoClearsRedo()
    {
        var doc = new XylEditDocument(); doc.ApplyDefinition(XylEditDocument.Decay());
        Assert.True(doc.Undo()); Assert.True(doc.ApplyDefinition(XylEditDocument.Blank() with { Name = "其他模型" }));
        Assert.False(doc.Redo());
    }
}