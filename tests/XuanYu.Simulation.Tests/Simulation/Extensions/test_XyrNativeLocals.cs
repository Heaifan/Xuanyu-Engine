using System.Linq.Expressions;
using System.Reflection;
using XuanYu.Runtime;
using Xunit;
using static XuanYu.Simulation.Tests.test_XyrNumericOutputReduction;

namespace XuanYu.Simulation.Tests;

public sealed class test_XyrNativeLocals
{
    [Theory]
    [InlineData("math.abs")]
    [InlineData("alias")]
    public void HundredNumericAssignmentsStayLocal(string id)
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(registry.Get("math.abs") with { Id = "alias" });
        var steps = new List<XyrWorkflowStep>();
        string last = "input";
        for (int i = 0; i < 100; i++)
        {
            steps.Add(Step("set", $"v{i}", $"{last}+0.125"));
            last = $"v{i}";
        }
        steps.Add(Step(id, "m", last));
        steps.Add(Step("output", "result", "m"));
        var reference = XyrWorkflowCompiler.Compile(steps, registry);
        foreach (var program in new[] { XyrCompiledWorkflowCompiler.Compile(steps, registry),
                     XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry) })
        {
            var layout = typeof(XyrCompiledWorkflowProgram).GetField("_layout",
                BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(program);
            Assert.Equal(2, Assert.IsType<XyrVariableSlotLayout>(layout).Count);
            foreach (int input in new[] { -20, 8 })
            {
                var ctx = Context(input, 0);
                double expected = Math.Abs(input + 12.5);
                Assert.Equal(expected, reference.Execute(ctx).Outputs["result"].AsNumber());
                Assert.Equal(expected, program.Execute(ctx).Outputs["result"].AsNumber());
            }
        }
    }

    [Fact]
    public void RepeatedWritesReadCurrentValueAndPreserveTrace()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var native = Step("math.abs", "x", "x-2");
        XyrWorkflowStep[] steps = [Step("set", "x", "input+1"), Step("set", "x", "x+1"), native,
            Step("output", "before", "x"), Step("set", "x", "x+1"), Step("output", "after", "x")];
        foreach (var program in new[] { XyrCompiledWorkflowCompiler.Compile(steps, registry),
                     XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry) })
        {
            var ctx = Context(-5, 0);
            var result = program.Execute(ctx);
            Assert.Equal(5, result.Outputs["before"].AsNumber());
            Assert.Equal(6, result.Outputs["after"].AsNumber());
            var trace = new XyrWorkflowTrace();
            Assert.Equal(6, program.ExecuteTraced(ctx, trace).Outputs["after"].AsNumber());
            var entry = Assert.Single(trace.Entries, e => e.StepId == native.Id);
            Assert.Equal(-3, entry.VariablesBefore["x"].AsNumber());
            Assert.Equal(5, entry.VariablesAfter["x"].AsNumber());
        }
    }

    [Theory]
    [InlineData(true, 3)]
    [InlineData(false, -3)]
    public void EmissionOrderDoesNotDetermineReadOrder(bool write, int expected)
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var abs = registry.Get("math.abs");
        registry.Register(abs with
        {
            Id = "conditional",
            Execute = (frame, args) => { if (write) abs.Execute(frame, args); },
            Compile = (step, context) =>
            {
                var read = context.Evaluate("x");
                return Expression.Block(Expression.IfThen(Expression.Constant(write), abs.Compile!(step, context)),
                    context.SetVariable("x", read));
            }
        });
        XyrWorkflowStep[] steps = [Step("set", "x", "input+1"), Step("conditional", "x", "x"),
            Step("output", "result", "x")];
        var ctx = Context(-4, 0);
        Assert.Equal(expected, XyrWorkflowCompiler.Compile(steps, registry).Execute(ctx).Outputs["result"].AsNumber());
        foreach (var program in new[] { XyrCompiledWorkflowCompiler.Compile(steps, registry),
                     XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry) })
            Assert.Equal(expected, program.Execute(ctx).Outputs["result"].AsNumber());
    }
}
