using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed class test_XYR02C02B02Suggestions
{
    [Fact]
    public void AbsoluteResultIsAvailableAfterBothBranchesAssignIt()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var draft = new XyrWorkflowDraft();
        var condition = draft.Insert(XyrWorkflowSlot.Root(0), registry.Get("if"));
        var yes = draft.Insert(new(condition.Id, false, 0), registry.Get("math.abs"));
        var output = draft.Insert(XyrWorkflowSlot.Root(1), registry.Get("output"));
        Assert.Empty(draft.AvailableVariables(output.Id));
        var no = draft.Insert(new(condition.Id, true, 0), registry.Get("set"));
        draft.SetArguments(no.Id, yes.Arguments);
        Assert.Equal(yes.Arguments["name"], Assert.Single(draft.AvailableVariables(output.Id)));
        Assert.Equal(yes.Arguments["name"], Assert.Single(draft.AssignedNames("math.abs")));
        Assert.Empty(draft.AvailableVariables(no.Id));
    }
}
