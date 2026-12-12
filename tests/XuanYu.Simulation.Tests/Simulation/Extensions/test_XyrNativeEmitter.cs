using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XyrNativeEmitter
{
    private static XyrWorkflowStep Step(string id, string value, string name = "x") =>
        new(id, new Dictionary<string, string> { ["name"] = name, ["value"] = value });

    private static XyrWorkflowStep Branch(XyrWorkflowStep child) =>
        new("if", new Dictionary<string, string> { ["condition"] = "true" }, [child]);

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void NativeWriteAndTraceAgreeAcrossSegmentBoundary(int depth)
    {
        var native = Step("math.abs", "x - 2");
        var nested = native;
        for (int i = 0; i < depth; i++) nested = Branch(nested);
        XyrWorkflowStep[] steps = [Step("set", "input"), nested, Step("output", "x + 1", "answer")];
        var registry = XyrWorkflowRegistry.CreateDefault();
        var ctx = test_XyrNumericOutputReduction.Context(-5, 0);
        var trace = new XyrWorkflowTrace();
        var whole = XyrCompiledWorkflowCompiler.Compile(steps);
        var split = XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry);
        Assert.Equal(8, XyrWorkflowCompiler.Compile(steps, registry).Execute(ctx).Outputs["answer"].AsNumber());
        Assert.Equal(8, whole.Execute(ctx).Outputs["answer"].AsNumber());
        Assert.Equal(8, split.Execute(ctx).Outputs["answer"].AsNumber());
        Assert.Equal(8, split.ExecuteTraced(ctx, trace).Outputs["answer"].AsNumber());
        var entry = Assert.Single(trace.Entries, item => item.StepId == native.Id);
        Assert.Equal("math.abs", entry.InstructionId);
        Assert.Equal(-5, entry.VariablesBefore["x"].AsNumber());
        Assert.Equal(7, entry.VariablesAfter["x"].AsNumber());
        Assert.Equal(XyrWorkflowTraceStatus.Completed, entry.Status);
    }

    [Theory]
    [InlineData("true")]
    [InlineData("1 / 0")]
    [InlineData("input * 1e308")]
    public void NativeFailuresRetainLocation(string value)
    {
        XyrWorkflowStep[] steps = [Step("math.abs", value)];
        var ctx = test_XyrNumericOutputReduction.Context(10, 0);
        var program = XyrWorkflowCompiler.Compile(steps, XyrWorkflowRegistry.CreateDefault());
        var expected = Assert.Throws<XylException>(() => program.Execute(ctx));
        foreach (var compiled in new[] { XyrCompiledWorkflowCompiler.Compile(steps),
                     XyrCompiledWorkflowCompiler.CompilePartitioned(steps) })
        {
            var trace = new XyrWorkflowTrace();
            var actual = Assert.Throws<XylException>(() => compiled.Execute(ctx));
            Assert.Equal(expected.Message, actual.Message);
            Assert.Equal(expected.Position, actual.Position);
            Assert.Throws<XylException>(() => compiled.ExecuteTraced(ctx, trace));
            var entry = Assert.Single(trace.Entries);
            Assert.Equal(steps[0].Id, entry.StepId);
            Assert.Equal(XyrWorkflowTraceStatus.Faulted, entry.Status);
        }
    }

    [Fact]
    public void NestedFallbackIdentifiesStepAndClearsOnTraceOrCompiledRegistration()
    {
        var session = new SimulationSession(new WorldScene());
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(registry.Get("math.abs") with { Id = "legacy", Compile = null });
        var legacy = Step("legacy", "-4");
        XyrWorkflowStep[] steps = [Branch(legacy)];
        var error = Assert.Throws<NotSupportedException>(() => XyrCompiledWorkflowCompiler.Compile(steps, registry));
        Assert.Contains("legacy", error.Message);
        Assert.Contains(legacy.Id.ToString(), error.Message);
        Assert.Contains("未提供编译发射器", error.Message);
        Assert.Equal(XyrWorkflowExecutionMode.Interpreted, session.RegisterWorkflow(new("a"), 1, 0, steps, registry));
        Assert.Equal(error.Message, session.LastWorkflowFallbackReason);
        Assert.Equal(XyrWorkflowExecutionMode.Traced, session.RegisterWorkflow(new("b"), 1, 1, steps, registry, new()));
        Assert.Null(session.LastWorkflowFallbackReason);
        session.RegisterWorkflow(new("c"), 1, 2, steps, registry);
        Assert.Equal(XyrWorkflowExecutionMode.Compiled,
            session.RegisterWorkflow(new("d"), 1, 3, [Step("math.abs", "-4")], registry));
        Assert.Null(session.LastWorkflowFallbackReason);
    }
}
