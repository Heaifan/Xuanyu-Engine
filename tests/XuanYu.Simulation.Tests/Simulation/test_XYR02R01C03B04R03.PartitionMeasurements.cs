using System.Diagnostics;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R03
{
    private void ComparePartition(Workload item)
    {
        var contexts = new[] { Context(8), Context(2) };
        var interpreted = Interpret(item.Steps);
        var whole = XyrCompiledWorkflowCompiler.Compile(item.Steps);
        var partitioned = XyrCompiledWorkflowCompiler.CompilePartitioned(item.Steps);
        foreach (int input in Enumerable.Range(0, 32))
        {
            var context = Context(input);
            var expected = interpreted.Execute(context);
            AssertSame(expected, item.Native(context));
            AssertSame(expected, whole.Execute(context));
            AssertSame(expected, partitioned.Execute(context));
        }
        Func<XyrMechanismContext, XyrMechanismResult>[] modes =
            [interpreted.Execute, whole.Execute, partitioned.Execute];
        double checksum = Measure(modes[0], contexts, 40000).Checksum;
        foreach (var mode in modes) Assert.Equal(checksum, Measure(mode, contexts, 40000).Checksum);
        var samples = new List<Sample>[] { [], [], [] };
        double expectedSum = Measure(modes[0], contexts, item.Runs).Checksum;
        for (int round = 0; round < 6; round++)
            for (int offset = 0; offset < 3; offset++)
            {
                int group = (round + offset) % 3;
                var sample = Measure(modes[group], contexts, item.Runs);
                Assert.Equal(expectedSum, sample.Checksum);
                samples[group].Add(sample);
            }
        var names = new[] { "解释", "整体", "分段" };
        var ms = samples.Select(group => Median(group.Select(s => s.Ms))).ToArray();
        for (int i = 0; i < names.Length; i++)
            output.WriteLine(FormattableString.Invariant(
                $"[XYR/B04/F01/汇总] {item.Name} | {names[i]} | ns/次={ms[i] * 1e6 / item.Runs:F2} | B/次={Median(samples[i].Select(s => (double)s.Bytes)) / item.Runs:F2} | 范围ms={samples[i].Min(s => s.Ms):F6}..{samples[i].Max(s => s.Ms):F6}"));
        var wholePrep = Preparation(item, contexts[0], XyrCompiledWorkflowCompiler.Compile);
        var splitPrep = Preparation(item, contexts[0], XyrCompiledWorkflowCompiler.CompilePartitioned);
        output.WriteLine(FormattableString.Invariant(
            $"[XYR/B04/F01/对照] {item.Name} | 指令={CountSteps(item.Steps)} | 整体/分段={ms[1] / ms[2]:F3}x | 解释/分段={ms[0] / ms[2]:F3}x | 整体准备ms={wholePrep:F6} | 分段准备ms={splitPrep:F6}"));
    }

    private static int CountSteps(IReadOnlyList<XyrWorkflowStep> steps) =>
        steps.Sum(step => 1 + CountSteps(step.Then ?? []) + CountSteps(step.Else ?? []));

    private static double Preparation(Workload item, XyrMechanismContext context,
        Func<IReadOnlyList<XyrWorkflowStep>, XyrCompiledWorkflowProgram> compile)
    {
        var samples = new double[5];
        for (int i = 0; i < samples.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            _ = compile(item.Steps).Execute(context);
            samples[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        return Median(samples);
    }
}