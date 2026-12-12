using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XyrEmissionDispatch
{
    [Fact]
    public void RegisteredAliasEmitsOncePerCompilationAndOnlyTraceCallsExecute()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        var native = registry.Get("math.abs");
        int emits = 0, executes = 0;
        registry.Register(native with
        {
            Id = "alias",
            Compile = (step, context) => { emits++; return native.Compile!(step, context); },
            Execute = (frame, args) => { executes++; native.Execute(frame, args); }
        });
        XyrWorkflowStep[] steps =
        [
            new("alias", new Dictionary<string, string> { ["value"] = "input", ["name"] = "x" }),
            new("output", new Dictionary<string, string> { ["value"] = "x", ["name"] = "answer" })
        ];
        var whole = XyrCompiledWorkflowCompiler.Compile(steps, registry);
        var split = XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry);
        Assert.Equal(2, emits);
        foreach (var program in new[] { whole, split })
        {
            foreach (int input in new[] { -5, 0, 7 })
            {
                var ctx = test_XyrNumericOutputReduction.Context(input, 0);
                Assert.Equal(Math.Abs(input), program.Execute(ctx).Outputs["answer"].AsNumber());
            }
        }
        Assert.Equal(2, emits);
        Assert.Equal(0, executes);
        split.ExecuteTraced(test_XyrNumericOutputReduction.Context(-1, 0), new());
        Assert.Equal(1, executes);
    }

    [Fact]
    public void CustomOutputCannotAccidentallyUseBuiltinCode()
    {
        var registry = new XyrWorkflowRegistry();
        registry.Register(new("output", "自定义输出", "测试", [], false, (_, _) => { }));
        XyrWorkflowStep[] steps = [new("output", new Dictionary<string, string>())];
        var error = Assert.Throws<NotSupportedException>(
            () => XyrCompiledWorkflowCompiler.CompilePartitioned(steps, registry));
        Assert.Contains("自定义实现", error.Message);
        var session = new SimulationSession(new WorldScene());
        Assert.Equal(XyrWorkflowExecutionMode.Interpreted, session.RegisterWorkflow(new("x"), 1, 0, steps, registry));
        Assert.Equal(error.Message, session.LastWorkflowFallbackReason);
    }
}
