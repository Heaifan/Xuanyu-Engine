using XuanYu.Core.Xyl;
using XuanYu.Runtime;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R03
{
    private sealed record Workload(string Name, XyrWorkflowStep[] Steps,
        Func<XyrMechanismContext, XyrMechanismResult> Native, int Runs);

    private static IEnumerable<Workload> Workloads()
    {
        yield return new("基础机制", [Step("set", "x", "input"),
            Branch("x>5", [Step("output", "result", "x*2")], [Step("output", "result", "x+1")])],
            NativeBasic, 100000);
        foreach (int count in new[] { 10, 50, 100 }) yield return Chain(count, false);
        yield return Chain(100, true);
        foreach (int depth in new[] { 4, 8 }) yield return Nested(depth);
        yield return new("复合公式", [Step("output", "result", "(input+3)^2/(input+1)+sqrt(input)")],
            NativeFormula, 100000);
    }

    private static Workload Chain(int count, bool distinct)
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
        return new(distinct ? $"独立变量-{count}" : $"重复变量-{count}", steps.ToArray(),
            c => NativeChain(c, count), 10000);
    }

    private static XyrMechanismResult NativeChain(XyrMechanismContext context, int count)
    {
        double x = Input(context);
        for (int i = 0; i < count; i++) x += 3;
        return Result(x);
    }

    private static Workload Nested(int depth) => new($"嵌套-{depth}",
        [Step("set", "x", "input"), NestedBranch(depth), Step("output", "result", "x")],
        c => NativeNested(c, depth), 10000);

    private static XyrWorkflowStep NestedBranch(int depth)
    {
        var yes = new List<XyrWorkflowStep> { Step("set", "x", "x-3") };
        var no = new List<XyrWorkflowStep> { Step("set", "x", "x+4") };
        if (depth > 1)
        {
            yes.Add(NestedBranch(depth - 1));
            no.Add(NestedBranch(depth - 1));
        }
        return Branch("x>5", yes, no);
    }

    private static XyrMechanismResult NativeNested(XyrMechanismContext context, int depth)
    {
        double x = Input(context);
        for (int i = 0; i < depth; i++) x = x > 5 ? x - 3 : x + 4;
        return Result(x);
    }

    private static XyrMechanismResult NativeBasic(XyrMechanismContext context)
    {
        double x = Input(context);
        return Result(x > 5 ? x * 2 : x + 1);
    }

    private static XyrMechanismResult NativeFormula(XyrMechanismContext context)
    {
        double x = Input(context);
        return Result(Math.Pow(x + 3, 2) / (x + 1) + Math.Sqrt(x));
    }

    private static double Input(XyrMechanismContext context) => context.Inputs["input"].AsNumber();
    private static XyrMechanismResult Result(double value) => new(new Dictionary<string, XylValue>(StringComparer.Ordinal)
    {
        ["result"] = XylValue.FromNumber(value)
    });
}