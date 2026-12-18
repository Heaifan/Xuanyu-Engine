using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B03
{
    [Fact]
    public void ReservedVariablesPreserveInputAndHistory()
    {
        var steps = new List<XyrWorkflowStep> { Step("set", "input", "input+1") };
        for (int i = 0; i < 100; i++)
            steps.Add(Step("set", $"v{i}", i == 0 ? "input+1" : $"v{i-1}+1"));
        steps.Add(Step("output", "result", "v99"));
        var program = XyrWorkflowCompiler.Compile(steps, XyrWorkflowRegistry.CreateDefault());
        var context = Context(8);
        var trace = new XyrWorkflowTrace();
        AssertResult(109, program.Execute(context));
        AssertResult(109, program.ExecuteTraced(context, trace));
        Assert.Equal(8d, context.Inputs["input"].AsNumber());
        Assert.Single(trace.Entries[0].VariablesBefore);
        Assert.False(trace.Entries[0].VariablesAfter.ContainsKey("v0"));
        Assert.Equal(101, trace.Entries[^1].VariablesAfter.Count);
        Assert.Equal(109d, trace.Entries[^1].VariablesAfter["v99"].AsNumber());
        AssertResult(103, program.Execute(Context(2)));
    }

    [Fact]
    public void ReservedVariablesCanGrowForNativeAndBranchInstructions()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(new("native", "原生扩展", "测试", [], false, (frame, _) =>
        {
            for (int i = 0; i < 100; i++)
                frame.SetVariable($"dynamic{i}", XylValue.FromNumber(i));
        }));
        var program = XyrWorkflowCompiler.Compile([
            Step("set", "a", "input"), Step("set", "b", "a+1"),
            new XyrWorkflowStep("if", new Dictionary<string, string> { ["condition"] = "a>5" },
                [new XyrWorkflowStep("native", new Dictionary<string, string>()),
                 Step("output", "result", "dynamic99+b")],
                [Step("output", "result", "b")])
        ], registry);
        var trace = new XyrWorkflowTrace();
        AssertResult(108, program.Execute(Context(8)));
        AssertResult(108, program.ExecuteTraced(Context(8), trace));
        Assert.Equal(103, trace.Entries[^1].VariablesAfter.Count);
        trace = new XyrWorkflowTrace();
        AssertResult(3, program.Execute(Context(2)));
        AssertResult(3, program.ExecuteTraced(Context(2), trace));
        Assert.Equal(3, trace.Entries[^1].VariablesAfter.Count);
        Assert.False(trace.Entries[^1].VariablesAfter.ContainsKey("dynamic99"));
    }
}