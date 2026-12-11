using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed class test_XYR02R01C03B02C01
{
    [Theory]
    [InlineData("8", "THEN", 16)]
    [InlineData("2", "ELSE", 3)]
    public void RealPreviewTracesOnlyExecutedBranch(string input, string branch, double expected)
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var draft = new XyrWorkflowDraft();
        var set = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("set"));
        draft.SetArguments(set.Id, Args("x", input));
        var condition = draft.Insert(XyrWorkflowSlot.Root(1), registry.Get("if"));
        draft.SetArguments(condition.Id, new Dictionary<string, string> { ["condition"] = "x>5" });
        var yes = draft.Insert(new(condition.Id, false, 0), registry.Get("output"));
        var no = draft.Insert(new(condition.Id, true, 0), registry.Get("output"));
        draft.SetArguments(yes.Id, Args("result", "x*2"));
        draft.SetArguments(no.Id, Args("result", "x+1"));
        var before = draft.Steps;
        var trace = new XyrWorkflowTrace();
        var result = XyrWorkflowPreview.Run(draft, registry, trace);
        Assert.Equal(expected, result.Result.Outputs["result"].AsNumber());
        Assert.Equal(expected, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["result"].AsNumber());
        Assert.Same(before, draft.Steps);
        Assert.Equal(new[] { set.Id, condition.Id, branch == "THEN" ? yes.Id : no.Id }, trace.Entries.Select(e => e.StepId));
        Assert.Equal(new[] { 1, 2, 3 }, trace.Entries.Select(e => e.Sequence));
        Assert.Equal(new[] { 0, 0, 1 }, trace.Entries.Select(e => e.Depth));
        Assert.All(trace.Entries, e => { Assert.Equal(1L, e.Tick); Assert.Null(e.Error); });
        Assert.Empty(trace.Entries[0].VariablesBefore);
        Assert.Equal(double.Parse(input, System.Globalization.CultureInfo.InvariantCulture), trace.Entries[0].VariablesAfter["x"].AsNumber());
        Assert.Equal(branch, Assert.Single(trace.Entries[1].Branches));
        Assert.Empty(trace.Entries[2].OutputsBefore);
        Assert.Equal(expected, trace.Entries[2].OutputsAfter["result"].AsNumber());
    }

    [Fact]
    public void FaultRetainsActualRecordsAndDoesNotRunLaterSteps()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var draft = new XyrWorkflowDraft();
        var first = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("set"));
        draft.SetArguments(first.Id, Args("x", "7"));
        var broken = draft.Insert(XyrWorkflowSlot.Root(1), registry.Get("set"));
        draft.SetArguments(broken.Id, Args("x", "missing+1"));
        draft.Insert(XyrWorkflowSlot.Root(2), registry.Get("output"));
        var trace = new XyrWorkflowTrace();
        Assert.ThrowsAny<Exception>(() => XyrWorkflowPreview.Run(draft, registry, trace));
        Assert.Equal(new[] { first.Id, broken.Id }, trace.Entries.Select(e => e.StepId));
        Assert.Null(trace.Entries[0].Error);
        Assert.NotNull(trace.Entries[1].Error);
        Assert.Equal(7d, trace.Entries[1].VariablesAfter["x"].AsNumber());
        draft.SetArguments(broken.Id, Args("x", "x+1"));
        var next = new XyrWorkflowTrace();
        XyrWorkflowPreview.Run(draft, registry, next);
        Assert.Equal(8d, next.Entries[1].VariablesAfter["x"].AsNumber());
        Assert.Equal(7d, trace.Entries[0].VariablesAfter["x"].AsNumber());
        Assert.Equal(2, trace.Entries.Count);
    }

    private static Dictionary<string, string> Args(string name, string value) =>
        new() { ["name"] = name, ["value"] = value };
}