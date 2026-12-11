using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed class test_XYR02R01C03B02C02
{
    [Theory]
    [InlineData("8", "THEN", 16)]
    [InlineData("2", "ELSE", 3)]
    public void StepPreservesCallStackAndSnapshots(string input, string branch, double expected)
    {
        var (draft, registry, set, condition, yes, no) = Fixture(input);
        var pauses = new List<IReadOnlyList<XyrWorkflowTraceEntry>>();
        var trace = new XyrWorkflowTrace(new XyrWorkflowDebugger([], (t, _) =>
        { pauses.Add(t.Snapshot()); return XyrWorkflowDebugCommand.Step; }));
        var result = XyrWorkflowPreview.Run(draft, registry, trace);
        Assert.Equal(expected, result.Result.Outputs["result"].AsNumber());
        Assert.Equal(3, pauses.Count);
        Assert.Equal(new[] { set, condition, branch == "THEN" ? yes : no }, pauses.Select(p => p.Last().StepId));
        Assert.All(pauses, p => Assert.Equal(XyrWorkflowTraceStatus.Waiting, p.Last().Status));
        Assert.Empty(pauses[0][0].VariablesBefore);
        Assert.Equal(XyrWorkflowTraceStatus.Completed, pauses[1][0].Status);
        Assert.Equal(XyrWorkflowTraceStatus.Running, pauses[2][1].Status);
        Assert.Equal(branch, Assert.Single(pauses[2][1].Branches));
        Assert.Empty(pauses[2][2].OutputsBefore);
        Assert.All(trace.Entries, e => Assert.Equal(XyrWorkflowTraceStatus.Completed, e.Status));
    }

    [Fact]
    public void ContinueStopsOnlyAtExecutedBreakpointAndCancelDoesNotExecuteIt()
    {
        var (draft, registry, set, _, yes, no) = Fixture("8");
        using var stop = new CancellationTokenSource();
        var pauses = new List<Guid>();
        var trace = new XyrWorkflowTrace(new XyrWorkflowDebugger([yes, no], (_, entry) =>
        {
            pauses.Add(entry.StepId); if (entry.StepId == yes) stop.Cancel();
            return XyrWorkflowDebugCommand.Continue;
        }, stop.Token));
        Assert.ThrowsAny<OperationCanceledException>(() => XyrWorkflowPreview.Run(draft, registry, trace));
        Assert.Equal(new[] { set, yes }, pauses);
        Assert.Equal(XyrWorkflowTraceStatus.Completed, trace.Entries[0].Status);
        Assert.Equal(XyrWorkflowTraceStatus.Stopped, trace.Entries[1].Status);
        Assert.Equal(XyrWorkflowTraceStatus.Stopped, trace.Entries[2].Status);
        Assert.Empty(trace.Entries[2].OutputsAfter);
        Assert.All(trace.Entries, e => Assert.Null(e.Error));
        Assert.Equal(16d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["result"].AsNumber());
    }

    [Fact]
    public void BreakpointsAreSessionLocalAndDoNotDirtySavedDocument()
    {
        var first = new XyrWorkflowDocument(); var second = new XyrWorkflowDocument();
        var step = first.Draft.Insert(XyrWorkflowSlot.Root(0), XyrWorkflowRegistry.CreateDefault().Get("set"));
        first.MarkSaved(Guid.NewGuid(), "test.xyrworkflow");
        string source = XyrWorkflowJson.Serialize(first.Draft.Steps);
        first.Breakpoints.Add(step.Id);
        Assert.Empty(second.Breakpoints); Assert.False(first.IsDirty);
        Assert.Equal(source, XyrWorkflowJson.Serialize(first.Draft.Steps));
    }

    private static (XyrWorkflowDraft, XyrWorkflowRegistry, Guid, Guid, Guid, Guid) Fixture(string input)
    {
        var registry = XyrWorkflowRegistry.CreateDefault(); var draft = new XyrWorkflowDraft();
        var set = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("set"));
        draft.SetArguments(set.Id, Args("x", input));
        var condition = draft.Insert(XyrWorkflowSlot.Root(1), registry.Get("if"));
        draft.SetArguments(condition.Id, new Dictionary<string, string> { ["condition"] = "x>5" });
        var yes = draft.Insert(new(condition.Id, false, 0), registry.Get("output"));
        var no = draft.Insert(new(condition.Id, true, 0), registry.Get("output"));
        draft.SetArguments(yes.Id, Args("result", "x*2")); draft.SetArguments(no.Id, Args("result", "x+1"));
        return (draft, registry, set.Id, condition.Id, yes.Id, no.Id);
    }

    private static Dictionary<string, string> Args(string name, string value) => new() { ["name"] = name, ["value"] = value };
}