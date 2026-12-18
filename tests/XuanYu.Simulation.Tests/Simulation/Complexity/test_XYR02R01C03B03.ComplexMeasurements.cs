using System.Diagnostics;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B03
{
    private readonly record struct ComplexSample(double Milliseconds, long Bytes, double Checksum,
        int Gen0, int Gen1, int Gen2);

    private void MeasureComplexGroups(ComplexCase item,
        List<(string Name, Func<XyrMechanismContext, XyrMechanismResult> Run)> modes,
        XyrMechanismContext[] contexts, double expected)
    {
        int rounds = modes.Count * 2;
        var samples = modes.Select(_ => new List<ComplexSample>()).ToArray();
        for (int round = 0; round < rounds; round++)
        {
            for (int offset = 0; offset < modes.Count; offset++)
            {
                int group = (round + offset) % modes.Count;
                var sample = MeasureComplex(modes[group].Run, contexts, item.Count);
                Assert.Equal(expected, sample.Checksum);
                samples[group].Add(sample);
                output.WriteLine(FormattableString.Invariant($"[XYR/R02/样本] {item.Name} | 轮={round + 1} | {modes[group].Name} | ms={sample.Milliseconds:F6} | B={sample.Bytes} | GC={sample.Gen0}/{sample.Gen1}/{sample.Gen2} | 校验={sample.Checksum}"));
            }
        }
        double native = Median(samples[0].Select(s => s.Milliseconds));
        for (int group = 0; group < modes.Count; group++)
            ReportComplexGroup(item, modes[group].Name, samples[group], native);
    }

    private void ReportComplexGroup(ComplexCase item, string name, List<ComplexSample> samples, double native)
    {
        double ms = Median(samples.Select(s => s.Milliseconds));
        double bytes = Median(samples.Select(s => (double)s.Bytes));
        double min = samples.Min(s => s.Milliseconds), max = samples.Max(s => s.Milliseconds);
        output.WriteLine(FormattableString.Invariant($"[XYR/R02/汇总] {item.Name} | {name} | 中位ms={ms:F6} | 范围ms={min:F6}..{max:F6} | ns/次={ms * 1e6 / item.Count:F2} | B/次={bytes / item.Count:F2} | 相对原生={ms / native:F3}x | GC合计={samples.Sum(s => s.Gen0)}/{samples.Sum(s => s.Gen1)}/{samples.Sum(s => s.Gen2)}"));
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(v => v).ToArray();
        return (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
    }

    private static ComplexSample MeasureComplex(Func<XyrMechanismContext, XyrMechanismResult> run,
        XyrMechanismContext[] contexts, int count)
    {
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        double checksum = 0;
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < count; i++) checksum += run(contexts[i & 1]).Outputs["result"].AsNumber();
        double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        return new(ms, bytes, checksum, GC.CollectionCount(0) - gen0,
            GC.CollectionCount(1) - gen1, GC.CollectionCount(2) - gen2);
    }
}