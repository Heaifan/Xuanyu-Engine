using System.Diagnostics;
using XuanYu.Runtime;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R03
{
    private static (double Interpreted, double Compiled) MeasurePreparation(Workload item,
        XyrMechanismContext context)
    {
        var interpreted = new double[5];
        var compiled = new double[5];
        for (int i = 0; i < 5; i++)
        {
            long start = Stopwatch.GetTimestamp();
            _ = Interpret(item.Steps).Execute(context);
            interpreted[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            start = Stopwatch.GetTimestamp();
            _ = XyrCompiledWorkflowCompiler.Compile(item.Steps).Execute(context);
            compiled[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        return (Median(interpreted), Median(compiled));
    }

    private void Report(Workload item, List<Sample>[] samples, (double Interpreted, double Compiled) preparation)
    {
        string[] names = ["原生C#", "XYR解释", "XYR整体编译"];
        double[] ms = samples.Select(group => Median(group.Select(s => s.Ms))).ToArray();
        for (int i = 0; i < names.Length; i++)
        {
            double bytes = Median(samples[i].Select(s => (double)s.Bytes));
            output.WriteLine(FormattableString.Invariant(
                $"[XYR/B04/R03/汇总] {item.Name} | {names[i]} | 次数={item.Runs} | ns/次={ms[i] * 1e6 / item.Runs:F2} | B/次={bytes / item.Runs:F2} | 相对原生={ms[i] / ms[0]:F3}x | 范围ms={samples[i].Min(s => s.Ms):F6}..{samples[i].Max(s => s.Ms):F6}"));
        }
        double saving = (ms[1] - ms[2]) / item.Runs;
        double extra = Math.Max(0, preparation.Compiled - preparation.Interpreted);
        string payback = saving > 0 ? FormattableString.Invariant($"{Math.Ceiling(extra / saving):F0}") : "未回本";
        output.WriteLine(FormattableString.Invariant(
            $"[XYR/B04/R03/对照] {item.Name} | 解释/编译={ms[1] / ms[2]:F3}x | 解释准备+首调ms={preparation.Interpreted:F6} | 编译准备+首调ms={preparation.Compiled:F6} | 理论回本次数={payback}"));
    }
}