using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed class test_XYR02R01C03B01
{
    [Theory]
    [InlineData("8", 16)]
    [InlineData("2", 3)]
    public void PreviewRunsCurrentDraftThroughScheduler(string value, double expected)
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var draft = new XyrWorkflowDraft();
        var set = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("set"));
        draft.SetArguments(set.Id, new Dictionary<string, string> { ["name"] = "x", ["value"] = value });
        var branch = draft.Insert(XyrWorkflowSlot.Root(1), registry.Get("if"));
        draft.SetArguments(branch.Id, new Dictionary<string, string> { ["condition"] = "x > 5" });
        var yes = draft.Insert(new(branch.Id, false, 0), registry.Get("output"));
        draft.SetArguments(yes.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "x*2" });
        var no = draft.Insert(new(branch.Id, true, 0), registry.Get("output"));
        draft.SetArguments(no.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "x+1" });
        var before = draft.Steps;
        var result = XyrWorkflowPreview.Run(draft, registry);
        Assert.Equal(1L, result.Tick);
        Assert.Equal(expected, result.Result.Outputs["result"].AsNumber());
        Assert.Same(before, draft.Steps);
        Assert.Equal(expected, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["result"].AsNumber());
    }

    [Fact]
    public void InvalidDraftFailsAndCanRunAfterCorrection()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var draft = new XyrWorkflowDraft();
        var step = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("output"));
        draft.SetArguments(step.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "" });
        Assert.Throws<ArgumentException>(() => XyrWorkflowPreview.Run(draft, registry));
        draft.SetArguments(step.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "42" });
        Assert.Equal(42d, XyrWorkflowPreview.Run(draft, registry).Result.Outputs["result"].AsNumber());
    }
}