using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed class test_XYR02R01C02
{
    private readonly XyrWorkflowRegistry _registry = XyrWorkflowRegistry.CreateDefault();

    [Fact]
    public void MoveIntoBranchAndUndoRedoPreserveIdsAndOrder()
    {
        var draft = new XyrWorkflowDraft(); var set = draft.Insert(XyrWorkflowSlot.Root(0), _registry.Get("set"));
        var branch = draft.Insert(XyrWorkflowSlot.Root(1), _registry.Get("if"));
        draft.Move(set.Id, new(branch.Id, false, 0));
        Assert.Equal(set.Id, Assert.Single(Assert.Single(draft.Steps).Then!).Id);
        draft.Undo(); Assert.Equal(new[] { set.Id, branch.Id }, draft.Steps.Select(s => s.Id));
        draft.Redo(); Assert.Equal(set.Id, Assert.Single(Assert.Single(draft.Steps).Then!).Id);
    }

    [Fact]
    public void CopyCreatesNewIdsRecursivelyAndSurvivesSourceDeletion()
    {
        var draft = new XyrWorkflowDraft(); var branch = draft.Insert(XyrWorkflowSlot.Root(0), _registry.Get("if"));
        var child = draft.Insert(new(branch.Id, true, 0), _registry.Get("output"));
        var snapshot = draft.Find(branch.Id).Step; draft.Delete(branch.Id);
        var copy = draft.Paste(snapshot, XyrWorkflowSlot.Root(0));
        Assert.NotEqual(branch.Id, copy.Id); Assert.NotEqual(child.Id, Assert.Single(copy.Else!).Id);
        XyrWorkflowCompiler.Compile(draft.Steps, _registry);
    }

    [Fact]
    public void MovingParentIntoDescendantRejectsWithoutChangingDraft()
    {
        var draft = new XyrWorkflowDraft(); var outer = draft.Insert(XyrWorkflowSlot.Root(0), _registry.Get("if"));
        var inner = draft.Insert(new(outer.Id, false, 0), _registry.Get("if")); var before = draft.Steps;
        Assert.Throws<InvalidOperationException>(() => draft.Move(outer.Id, new(inner.Id, true, 0)));
        Assert.Same(before, draft.Steps);
    }

    [Fact]
    public void ParameterEditsAndReorderUseRealCompilerAndScheduler()
    {
        var draft = new XyrWorkflowDraft(); var output = draft.Insert(XyrWorkflowSlot.Root(0), _registry.Get("output"));
        var set = draft.Insert(XyrWorkflowSlot.Root(1), _registry.Get("set"));
        draft.SetArguments(set.Id, new Dictionary<string, string> { ["name"] = "x", ["value"] = "7" });
        draft.SetArguments(output.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "x*2" });
        draft.Move(output.Id, XyrWorkflowSlot.Root(2));
        Assert.Equal(new[] { set.Id, output.Id }, draft.Steps.Select(s => s.Id));
        var session = new SimulationSession(new WorldScene()); var results = new List<XyrMechanismExecution>();
        session.MechanismExecuted += results.Add;
        session.RegisterMechanism(new XyrMechanismDefinition("草稿"), 1, 0,
            XyrWorkflowCompiler.Compile(draft.Steps, _registry).Execute);
        session.Start(42); session.Step();
        Assert.Equal(14d, Assert.Single(results).Result.Outputs["result"].AsNumber()); session.Stop();
    }

    [Fact]
    public void UndoThenEditClearsRedoAndKeepsPreviousArguments()
    {
        var draft = new XyrWorkflowDraft(); var step = draft.Insert(XyrWorkflowSlot.Root(0), _registry.Get("set"));
        draft.SetArguments(step.Id, new Dictionary<string, string> { ["name"] = "x", ["value"] = "5" });
        draft.Undo(); Assert.Equal("0", draft.Find(step.Id).Step.Arguments["value"]); Assert.True(draft.CanRedo);
        draft.Delete(step.Id); Assert.Empty(draft.Steps); Assert.False(draft.CanRedo);
        draft.Undo(); Assert.Equal(step.Id, Assert.Single(draft.Steps).Id);
    }
}