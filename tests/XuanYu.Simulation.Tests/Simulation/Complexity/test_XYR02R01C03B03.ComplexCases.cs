using XuanYu.Core.Xyl;
using XuanYu.Runtime;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B03
{
    private static ComplexCase ChainCase(int count, bool distinct)
    {
        var steps = new List<XyrWorkflowStep> { Step("set", "x", "input") };
        string previous = "x";
        for (int i = 1; i <= count; i++)
        {
            string next = distinct ? $"v{i}" : "x";
            steps.Add(Step("set", next, previous + "+3"));
            previous = next;
        }
        steps.Add(Step("output", "result", previous));
        var program = XyrWorkflowCompiler.Compile(steps, XyrWorkflowRegistry.CreateDefault());
        int runs = distinct ? 1000 : count == 10 ? 10000 : 5000;
        return new(distinct ? $"A-独立变量-{count}" : $"A-重复变量-{count}",
            runs, count + 2, 0, 8 + 3 * count, 2 + 3 * count, program, c => NativeChain(c, count));
    }

    private static XyrMechanismResult NativeChain(XyrMechanismContext context, int count)
    {
        double x = context.Inputs["input"].AsNumber();
        for (int i = 0; i < count; i++) x += 3;
        return ComplexResult(x);
    }

    private static ComplexCase NestedCase(int depth)
    {
        var program = XyrWorkflowCompiler.Compile([
            Step("set", "x", "input"), NestedBranch(depth), Step("output", "result", "x")
        ], XyrWorkflowRegistry.CreateDefault());
        return new($"B-嵌套-{depth}", 10000, depth * 2 + 2, depth,
            depth == 4 ? 3 : 5, depth == 4 ? 4 : 6, program, c => NativeNested(c, depth));
    }

    private static XyrWorkflowStep NestedBranch(int depth)
    {
        var then = new List<XyrWorkflowStep> { Step("set", "x", "x-3") };
        var otherwise = new List<XyrWorkflowStep> { Step("set", "x", "x+4") };
        if (depth > 1)
        {
            then.Add(NestedBranch(depth - 1));
            otherwise.Add(NestedBranch(depth - 1));
        }
        return new("if", new Dictionary<string, string> { ["condition"] = "x>5" }, then, otherwise);
    }

    private static XyrMechanismResult NativeNested(XyrMechanismContext context, int depth)
    {
        double x = context.Inputs["input"].AsNumber();
        for (int i = 0; i < depth; i++) x = x > 5 ? x - 3 : x + 4;
        return ComplexResult(x);
    }

    private static XyrMechanismResult ComplexResult(double value) =>
        new(new Dictionary<string, XylValue>(StringComparer.Ordinal)
            { ["result"] = XylValue.FromNumber(value) });
}