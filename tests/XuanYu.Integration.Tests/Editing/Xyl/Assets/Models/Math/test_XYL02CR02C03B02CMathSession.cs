using System.Text.Json;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02CR02C03B02CMathSession
{
    private const string Source = """
        {"name":"Double","inputs":{"x":3},"formulas":{"y":"x*2"},"outputs":["y"]}
        """;

    [Fact]
    public void SourceEditsAndHistoryPreserveLastValidDeclaration()
    {
        var session = new XylMathEditSession();
        Assert.False(session.IsDirty); Assert.Empty(session.Definition.Outputs);
        Assert.True(session.ApplySource(Source)); Assert.True(session.IsDirty);
        Assert.False(session.ApplySource(session.Source));
        string original = session.Source;
        Assert.ThrowsAny<JsonException>(() => session.ApplySource("{"));
        Assert.Equal(original, session.Source);
        Assert.True(session.ApplySource(Source.Replace("x*2", "x*3")));
        Assert.True(session.Undo()); Assert.Equal(original, session.Source);
        Assert.True(session.Redo()); Assert.Equal("x*3", Assert.Single(session.Definition.Formulas).Expression);
        session.New(); Assert.False(session.IsDirty); Assert.False(session.Undo()); Assert.False(session.Redo());
    }

    [Fact]
    public void IncompleteDraftCannotExecuteOrSave()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylMathEditSession();
        Assert.Throws<XylModelException>(() => session.Save(resources, "Blank"));
        Assert.True(session.ApplySource(Source.Replace("x*2", "unknown*2")));
        Assert.Throws<XylModelException>(() => session.Evaluate(resources));
        Assert.Throws<XylModelException>(() => session.Save(resources, "Invalid"));
        Assert.Empty(resources.XylModelFiles()); Assert.True(session.IsDirty);
        session.ApplySource(Source); Assert.Equal(6d, session.Evaluate(resources).Values["y"].AsNumber());
    }

    [Fact]
    public void SaveOpenUpdateAndSaveAsKeepIdentity()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylMathEditSession();
        session.ApplySource(Source); string path = session.Save(resources, "Double"); Guid id = session.AssetId!.Value;
        Assert.False(session.IsDirty); Assert.Equal(id, resources.ReadIdentity(path));
        session.New(); var opened = resources.OpenXylModel(path);
        session.Open(opened.AssetId, Assert.IsType<XylCompiledMathModel>(opened.Model));
        Assert.False(session.IsDirty); Assert.False(session.Undo());
        session.ApplySource(Source.Replace("x*2", "x*3"));
        Assert.Equal(path, session.Save(resources)); Assert.False(session.IsDirty);
        Assert.Equal(9d, resources.LoadXylModel(id).Evaluate()["y"].AsNumber());
        string copy = session.Save(resources, "Copy"); Assert.NotEqual(id, session.AssetId);
        Assert.Equal(session.AssetId, resources.ReadIdentity(copy));
        Assert.Equal(2, resources.XylModelFiles().Count);
    }

    [Fact]
    public void InvalidUpdateLeavesSavedSourceAndIdentityUntouched()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylMathEditSession(); session.ApplySource(Source);
        string path = session.Save(resources, "Double"); Guid id = session.AssetId!.Value; string saved = File.ReadAllText(path);
        session.ApplySource(Source.Replace("x*2", "y+1"));
        Assert.Throws<XylModelException>(() => session.Save(resources));
        Assert.Equal(saved, File.ReadAllText(path)); Assert.Equal(id, resources.ReadIdentity(path)); Assert.True(session.IsDirty);
        Assert.True(session.Undo()); Assert.False(session.IsDirty);
    }

    [Fact]
    public void CalculationUsesCurrentReferencedAssetAndRealTrace()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylMathEditSession(); session.ApplySource(Source);
        session.Save(resources, "Double"); Guid id = session.AssetId!.Value; session.New();
        var model = XylMathModelJson.Deserialize(Source.Replace("x*2", "Double(x)")) with
        { Name = "Caller", References = new Dictionary<string, Guid> { ["Double"] = id } };
        session.ApplyDefinition(model); var trace = session.Evaluate(resources);
        Assert.True(trace.Succeeded); Assert.Equal(6d, Assert.Single(trace.Outputs).Trace.Value!.Value.AsNumber());
        resources.UpdateXylMathModel(id, XylMathModelJson.Deserialize(Source.Replace("x*2", "x*4")));
        Assert.Equal(12d, session.Evaluate(resources).Values["y"].AsNumber());
    }
}