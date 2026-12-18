using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R03
{
    [Fact]
    public void BranchAssignmentAndShortCircuitMatch()
    {
        XyrWorkflowStep[] steps = [Branch("input>5", [Step("set", "branch", "0")]),
            Step("output", "value", "if(input>5,branch,7)"),
            Step("output", "flag", "false && missing>0")];
        var program = XyrCompiledWorkflowCompiler.Compile(steps);
        foreach (double input in new[] { 8d, 2d, 8d })
            AssertSame(Interpret(steps).Execute(Context(input)), program.Execute(Context(input)));
    }

    [Fact]
    public void UnexecutedAssignmentIsNotInitialized()
    {
        XyrWorkflowStep[] steps = [Branch("input>5", [Step("set", "branch", "0")]),
            Step("output", "value", "branch")];
        var program = XyrCompiledWorkflowCompiler.Compile(steps);
        AssertSame(Interpret(steps).Execute(Context(8)), program.Execute(Context(8)));
        var expected = Assert.Throws<XylException>(() => Interpret(steps).Execute(Context(2)));
        var actual = Assert.Throws<XylException>(() => program.Execute(Context(2)));
        Assert.Equal(expected.Message, actual.Message);
        Assert.Equal(expected.Position, actual.Position);
    }

    [Fact]
    public void ConditionTypeErrorMatches()
    {
        XyrWorkflowStep[] steps = [Branch("input", [Step("output", "result", "1")])];
        var context = Context(8);
        var program = XyrCompiledWorkflowCompiler.Compile(steps);
        var expected = Assert.Throws<XylException>(() => Interpret(steps).Execute(context));
        var actual = Assert.Throws<XylException>(() => program.Execute(context));
        Assert.Equal(expected.Message, actual.Message);
        Assert.Equal(expected.Position, actual.Position);
    }

    [Fact]
    public void TracedExecutionPreservesBreakpointsAndStepIds()
    {
        var first = Step("set", "x", "input");
        var last = Step("output", "result", "x+1");
        XyrWorkflowStep[] steps = [first, last];
        var program = XyrCompiledWorkflowCompiler.Compile(steps);
        var pauses = new List<Guid>();
        var debugger = new XyrWorkflowDebugger([last.Id], (_, entry) =>
        {
            pauses.Add(entry.StepId);
            return XyrWorkflowDebugCommand.Continue;
        });
        var trace = new XyrWorkflowTrace(debugger);
        AssertSame(program.Execute(Context(8)), program.ExecuteTraced(Context(8), trace));
        Assert.Equal(new[] { first.Id, last.Id }, pauses.ToArray());
        Assert.Equal(new[] { first.Id, last.Id }, trace.Entries.Select(e => e.StepId).ToArray());
        Assert.Equal(8d, trace.Entries[1].VariablesBefore["x"].AsNumber());
    }

    [Fact]
    public void InvalidStepsUseOriginalValidation()
    {
        var step = Step("set", "x", "1");
        XyrWorkflowStep[] steps = [step, step];
        var expected = Assert.Throws<ArgumentException>(() => Interpret(steps));
        var actual = Assert.Throws<ArgumentException>(() => XyrCompiledWorkflowCompiler.Compile(steps));
        Assert.Equal(expected.Message, actual.Message);
    }
}