using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B03
{
    [Fact]
    public void OptimizedSnapshotsShareUnchangedStateAndPreserveHistory()
    {
        var program = XyrWorkflowCompiler.Compile([
            Step("set", "x", "input"), Step("set", "x", "x+1"),
            Step("set", "X", "x+2"), Step("output", "result", "X"),
            Step("output", "result", "x")
        ], XyrWorkflowRegistry.CreateDefault());
        var trace = new XyrWorkflowTrace();
        AssertResult(9, program.Execute(Context(8)));
        AssertResult(9, program.ExecuteTraced(Context(8), trace));
        var records = trace.Snapshot();
        Assert.False(records[0].VariablesBefore.ContainsKey("x"));
        Assert.Equal(8d, records[0].VariablesAfter["x"].AsNumber());
        Assert.Same(trace.Entries[0].VariablesAfter, trace.Entries[1].VariablesBefore);
        Assert.Equal(9d, records[1].VariablesAfter["x"].AsNumber());
        Assert.False(records[1].VariablesAfter.ContainsKey("X"));
        Assert.Equal(11d, records[2].VariablesAfter["X"].AsNumber());
        Assert.Same(trace.Entries[3].VariablesBefore, trace.Entries[3].VariablesAfter);
        Assert.Same(trace.Entries[0].OutputsBefore, trace.Entries[2].OutputsAfter);
        Assert.Equal(11d, records[3].OutputsAfter["result"].AsNumber());
        Assert.Equal(9d, records[4].OutputsAfter["result"].AsNumber());
        AssertResult(3, program.ExecuteTraced(Context(2), trace));
        Assert.Equal(10, trace.Entries.Count);
        Assert.Equal(9d, records[4].OutputsAfter["result"].AsNumber());
        Assert.False(trace.Entries[5].VariablesBefore.ContainsKey("x"));
        Assert.Empty(trace.Entries[5].OutputsBefore);
    }

    [Fact]
    public void OptimizedSnapshotsObserveNativeInstructionAndNestedPause()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(new("native", "原生扩展", "测试", [], false, (frame, _) =>
        {
            var live = frame.Variables;
            frame.SetVariable("x", XylValue.FromNumber(8));
            Assert.Equal(8d, live["x"].AsNumber());
            frame.SetOutput("result", XylValue.FromNumber(16));
        }));
        var native = new XyrWorkflowStep("native", new Dictionary<string, string>());
        var program = XyrWorkflowCompiler.Compile([
            new XyrWorkflowStep("if", new Dictionary<string, string> { ["condition"] = "input>5" }, [native])
        ], registry);
        IReadOnlyList<XyrWorkflowTraceEntry>? paused = null;
        var trace = new XyrWorkflowTrace(new XyrWorkflowDebugger([native.Id], (current, entry) =>
        {
            if (entry.StepId == native.Id) paused = current.Snapshot();
            return XyrWorkflowDebugCommand.Continue;
        }));
        AssertResult(16, program.Execute(Context(8)));
        AssertResult(16, program.ExecuteTraced(Context(8), trace));
        var before = Assert.IsAssignableFrom<IReadOnlyList<XyrWorkflowTraceEntry>>(paused);
        Assert.Equal(2, before.Count);
        Assert.Empty(before[1].OutputsBefore);
        Assert.False(before[1].VariablesBefore.ContainsKey("x"));
        Assert.Equal(XyrWorkflowTraceStatus.Waiting, before[1].Status);
        Assert.Equal(16d, trace.Entries[0].OutputsAfter["result"].AsNumber());
        Assert.Equal(8d, trace.Entries[1].VariablesAfter["x"].AsNumber());
        Assert.Empty(before[1].OutputsAfter);
    }
}