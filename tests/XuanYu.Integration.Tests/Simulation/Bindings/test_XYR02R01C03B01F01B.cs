using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed class test_XYR02R01C03B01F01B
{
    private readonly XyrWorkflowRegistry _registry = XyrWorkflowRegistry.CreateDefault();
    private readonly XyrWorkflowDraft _draft = new();

    [Fact]
    public void SuggestionsFollowBranchesAndJoin()
    {
        var x = Add("set", XyrWorkflowSlot.Root(0), "x", "8");
        var branch = _draft.Insert(XyrWorkflowSlot.Root(1), _registry.Get("if"));
        _draft.SetArguments(branch.Id, new Dictionary<string, string> { ["condition"] = "x > 5" });
        Add("set", new(branch.Id, false, 0), "yesOnly", "1");
        Add("set", new(branch.Id, false, 1), "joined", "x*2");
        var yes = Add("output", new(branch.Id, false, 2), "result", "joined");
        Add("set", new(branch.Id, true, 0), "noOnly", "2");
        Add("set", new(branch.Id, true, 1), "joined", "x+1");
        var no = Add("output", new(branch.Id, true, 2), "result", "joined");
        var end = Add("output", XyrWorkflowSlot.Root(2), "final", "joined");
        Assert.Empty(_draft.AvailableVariables(x.Id));
        Assert.Equal(new[] { "x" }, _draft.AvailableVariables(branch.Id));
        Assert.Equal(new[] { "joined", "x", "yesOnly" }, _draft.AvailableVariables(yes.Id));
        Assert.Equal(new[] { "joined", "noOnly", "x" }, _draft.AvailableVariables(no.Id));
        Assert.Equal(new[] { "joined", "x" }, _draft.AvailableVariables(end.Id));
        Assert.Equal(new[] { "final", "result" }, _draft.AssignedNames("output"));
        Assert.Equal(16d, XyrWorkflowPreview.Run(_draft, _registry).Result.Outputs["final"].AsNumber());
        _draft.SetArguments(x.Id, new Dictionary<string, string> { ["name"] = "x", ["value"] = "2" });
        Assert.Equal(3d, XyrWorkflowPreview.Run(_draft, _registry).Result.Outputs["result"].AsNumber());
    }

    [Fact]
    public void NameChangesAreUndoableAndOutputsAreNotVariables()
    {
        var set = Add("set", XyrWorkflowSlot.Root(0), "x", "8");
        var output = Add("output", XyrWorkflowSlot.Root(1), "result", "x");
        var later = Add("output", XyrWorkflowSlot.Root(2), "copy", "x");
        _draft.SetArguments(set.Id, new Dictionary<string, string> { ["name"] = "speed", ["value"] = "8" });
        Assert.Equal(new[] { "speed" }, _draft.AvailableVariables(output.Id));
        Assert.Equal(new[] { "speed" }, _draft.AvailableVariables(later.Id));
        _draft.Undo(); Assert.Equal(new[] { "x" }, _draft.AvailableVariables(output.Id));
        _draft.Redo(); Assert.Equal(new[] { "speed" }, _draft.AvailableVariables(output.Id));
    }

    private XyrWorkflowStep Add(string kind, XyrWorkflowSlot slot, string name, string value)
    {
        var step = _draft.Insert(slot, _registry.Get(kind));
        _draft.SetArguments(step.Id, new Dictionary<string, string> { ["name"] = name, ["value"] = value });
        return step;
    }
}