using XuanYu.Editor.Xyr;
using XuanYu.Editor.Source;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed class test_XYR02R01C03B01F01C
{
    [Fact]
    public void SourceEditIsUndoableAndInvalidSourcePreservesDraft()
    {
        var draft = new XyrWorkflowDraft();
        var registry = XyrWorkflowRegistry.CreateDefault();
        var step = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("set"));
        var output = draft.Insert(XyrWorkflowSlot.Root(1), registry.Get("output"));
        draft.SetArguments(output.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "x * 2" });
        string initial = XyrWorkflowJson.Serialize(draft.Steps);
        string edited = initial.Replace("\"value\": \"0\"", "\"value\": \"8\"");
        draft.ApplySource(edited);
        Assert.Equal("8", draft.Find(step.Id).Step.Arguments["value"]);
        Assert.Equal(16d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["result"].AsNumber());
        var valid = draft.Steps;
        Assert.ThrowsAny<Exception>(() => draft.ApplySource("{"));
        Assert.Same(valid, draft.Steps);
        Assert.ThrowsAny<Exception>(() => draft.ApplySource(edited.Replace("\"set\"", "\"unknown\"")));
        Assert.Same(valid, draft.Steps);
        draft.ApplySource(edited); Assert.Same(valid, draft.Steps);
        draft.Undo(); Assert.Equal("0", draft.Find(step.Id).Step.Arguments["value"]);
        draft.Redo(); Assert.Same(valid, draft.Steps);
    }
    [Fact]
    public void NestedStepsKeepStableIdsAndSourceRanges()
    {
        var draft = new XyrWorkflowDraft(); var registry = XyrWorkflowRegistry.CreateDefault();
        var branch = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("if"));
        var step = draft.Insert(new(branch.Id, false, 0), registry.Get("output"));
        draft.SetComment(step.Id, "中文注释");
        string source = XyrWorkflowJson.Serialize(draft.Steps);
        var index = new JsonSourceIndex(source);
        var path = new[] { "steps", "0", "then", "0" };
        Assert.Equal(step.Id, Guid.Parse(index.Identity(path)!));
        var range = index.Find([..path, "comment"]);
        Assert.NotNull(range);
        Assert.Equal(path, index.At(range!.Start + 1)!.Path[..path.Length]);
        var loaded = XyrWorkflowJson.Deserialize(source);
        Assert.Equal(step.Id, loaded[0].Then![0].Id);
        Assert.Equal("中文注释", loaded[0].Then![0].Comment);
    }
    [Fact]
    public void DocumentsKeepIndependentHistoriesAndPendingSource()
    {
        var first = new XyrWorkflowDocument(); var second = new XyrWorkflowDocument();
        var registry = XyrWorkflowRegistry.CreateDefault();
        first.Draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("set"));
        second.Draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("output"));
        first.MarkSaved(Guid.NewGuid(), "a.xyrworkflow");
        Assert.False(first.IsDirty); Assert.True(second.IsDirty);
        second.PendingSource = "{"; first.Draft.Undo();
        Assert.Empty(first.Draft.Steps); Assert.Single(second.Draft.Steps);
        Assert.Equal("{", second.PendingSource); Assert.True(first.IsDirty);
        first.Draft.Redo(); Assert.False(first.IsDirty);
        second.Draft.Undo(); Assert.True(second.IsDirty);
        second.PendingSource = null; Assert.False(second.IsDirty);
    }
}