using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed class test_XYR02R01C03AF01
{
    private readonly XyrWorkflowRegistry _registry = XyrWorkflowRegistry.CreateDefault();

    [Fact]
    public void CommentMovesCopiesAndUndoesWithStep()
    {
        var draft = new XyrWorkflowDraft(); var set = draft.Insert(XyrWorkflowSlot.Root(0), _registry.Get("set"));
        var branch = draft.Insert(XyrWorkflowSlot.Root(1), _registry.Get("if"));
        draft.SetComment(set.Id, "初始值");
        draft.Move(set.Id, new(branch.Id, false, 0));
        var copy = draft.Paste(draft.Find(branch.Id).Step, XyrWorkflowSlot.Root(1));
        Assert.Equal("初始值", Assert.Single(copy.Then!).Comment);
        Assert.NotEqual(set.Id, Assert.Single(copy.Then!).Id);
        draft.Undo(); draft.Undo(); Assert.Equal("初始值", draft.Find(set.Id).Step.Comment);
        draft.Undo(); Assert.Null(draft.Find(set.Id).Step.Comment);
        draft.Redo(); Assert.Equal("初始值", draft.Find(set.Id).Step.Comment);
        draft.SetComment(set.Id, "  "); Assert.Null(draft.Find(set.Id).Step.Comment);
    }

    [Fact]
    public void CommentAndArgumentsAreOneUndoAndDoNotAffectExecution()
    {
        var draft = new XyrWorkflowDraft(); var output = draft.Insert(XyrWorkflowSlot.Root(0), _registry.Get("output"));
        draft.SetDetails(output.Id, new Dictionary<string, string> { ["name"] = "result", ["value"] = "7*2" }, "不是表达式：!!!");
        draft.Undo(); Assert.Null(draft.Find(output.Id).Step.Comment); Assert.Equal("0", draft.Find(output.Id).Step.Arguments["value"]);
        draft.Redo(); var session = new SimulationSession(new WorldScene()); var results = new List<XyrMechanismExecution>();
        session.MechanismExecuted += results.Add;
        session.RegisterMechanism(new XyrMechanismDefinition("注释测试"), 1, 0, XyrWorkflowCompiler.Compile(draft.Steps, _registry).Execute);
        session.Start(42); session.Step();
        Assert.Equal(14d, Assert.Single(results).Result.Outputs["result"].AsNumber()); session.Stop();
    }
}