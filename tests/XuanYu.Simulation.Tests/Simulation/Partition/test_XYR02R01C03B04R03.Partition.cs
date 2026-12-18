using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R03
{
    [Fact]
    [Trait("Category", "XYRPerformance")]
    public void ComparePartitionedBranches()
    {
        foreach (var item in Workloads())
            ComparePartition(item);
        foreach (int depth in new[] { 4, 8 })
        {
            var item = new Workload($"线性条件-{depth}",
                [Step("set", "x", "input"), LinearBranch(depth), Step("output", "result", "x")],
                c => InterpretLinear(c, depth), 10000);
            ComparePartition(item);
        }
    }

    private static XyrWorkflowStep LinearBranch(int depth)
    {
        var yes = new List<XyrWorkflowStep> { Step("set", "x", "x-3") };
        if (depth > 1) yes.Add(LinearBranch(depth - 1));
        return Branch("x>5", yes, [Step("set", "x", "x+4")]);
    }

    private static XyrMechanismResult InterpretLinear(XyrMechanismContext context, int depth)
    {
        double x = Input(context);
        for (int i = 0; i < depth; i++)
        {
            if (x <= 5) return Result(x + 4);
            x -= 3;
        }
        return Result(x);
    }

    [Fact]
    public void PartitionPreservesStateAndErrorsAcrossBoundary()
    {
        XyrWorkflowStep step = Branch("input>0", [Step("set", "x", "x+1")]);
        for (int i = 0; i < 7; i++) step = Branch("input>0", [step]);
        XyrWorkflowStep[] steps = [Step("set", "x", "input"), step, Step("output", "result", "x")];
        var compiled = XyrCompiledWorkflowCompiler.CompilePartitioned(steps);
        var interpreted = Interpret(steps);
        foreach (double input in new[] { 8d, -2d, 0d, 8d })
        {
            var context = Context(input);
            AssertSame(interpreted.Execute(context), compiled.Execute(context));
            AssertSame(interpreted.Execute(context), compiled.ExecuteTraced(context, new XyrWorkflowTrace()));
        }
        step = Branch("input>0", [Step("output", "result", "missing+1")]);
        for (int i = 0; i < 7; i++) step = Branch("input>0", [step]);
        var errorSteps = new[] { step };
        var errorProgram = XyrCompiledWorkflowCompiler.CompilePartitioned(errorSteps);
        AssertSame(Interpret(errorSteps).Execute(Context(0)), errorProgram.Execute(Context(0)));
        var expected = Assert.Throws<XuanYu.Core.Xyl.XylException>(() => Interpret(errorSteps).Execute(Context(8)));
        var actual = Assert.Throws<XuanYu.Core.Xyl.XylException>(() => errorProgram.Execute(Context(8)));
        Assert.Equal(expected.Message, actual.Message);
        Assert.Equal(expected.Position, actual.Position);
    }
}