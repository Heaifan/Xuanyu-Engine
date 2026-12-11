using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B03
{
    private sealed record ComplexCase(string Name, int Count, int Steps, int Depth,
        double Expected8, double Expected2, XyrWorkflowProgram Program,
        Func<XyrMechanismContext, XyrMechanismResult> Direct,
        Func<XyrMechanismContext, XyrMechanismResult>? Model = null);

    [Fact]
    [Trait("Category", "XYRPerformance")]
    public void CompareComplexMechanisms()
    {
        RunComplexCase(new("R01-复测", 100000, 3, 1, 16, 3, CreateProgram(), Native));
        foreach (int count in new[] { 10, 50, 100 }) RunComplexCase(ChainCase(count, false));
        RunComplexCase(ChainCase(100, true));
        foreach (int depth in new[] { 4, 8 }) RunComplexCase(NestedCase(depth));
    }

    private void RunComplexCase(ComplexCase item)
    {
        var contexts = new[] { Context(8), Context(2) };
        ValidateComplexCase(item, contexts[0], item.Expected8);
        ValidateComplexCase(item, contexts[1], item.Expected2);
        var modes = new List<(string Name, Func<XyrMechanismContext, XyrMechanismResult> Run)>
        {
            ("A/原生C#", item.Direct), ("B/XYR无追踪", item.Program.Execute),
            ("C/XYR有追踪", c => item.Program.ExecuteTraced(c, new XyrWorkflowTrace()))
        };
        if (item.Model is { } model) modes.Add(("D/XYL真实模型", model));
        int warmup = item.Name == "R01-复测" ? 20000 : Math.Min(2000, item.Count);
        double expected = (item.Expected8 + item.Expected2) * item.Count / 2d;
        foreach (var mode in modes)
        {
            Assert.Equal((item.Expected8 + item.Expected2) * warmup / 2d,
                MeasureComplex(mode.Run, contexts, warmup).Checksum);
        }
        output.WriteLine($"[XYR/R02/实验] {item.Name} | 次数={item.Count} | 实际指令={item.Steps} | 深度={item.Depth} | 预热={warmup}/组 | 轮次={modes.Count * 2} | 服务端GC={System.Runtime.GCSettings.IsServerGC}");
        MeasureComplexGroups(item, modes, contexts, expected);
    }

    private static void ValidateComplexCase(ComplexCase item, XyrMechanismContext context, double expected)
    {
        AssertResult(expected, item.Direct(context));
        AssertResult(expected, item.Program.Execute(context));
        var trace = new XyrWorkflowTrace();
        AssertResult(expected, item.Program.ExecuteTraced(context, trace));
        Assert.Equal(item.Steps, trace.Entries.Count);
        Assert.Equal(item.Depth, trace.Entries.Max(entry => entry.Depth));
        Assert.All(trace.Entries, entry => Assert.Equal(XyrWorkflowTraceStatus.Completed, entry.Status));
        Assert.Equal(expected, trace.Entries[^1].OutputsAfter["result"].AsNumber());
        if (item.Model is { } model) AssertResult(expected, model(context));
    }
}