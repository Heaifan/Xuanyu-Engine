using System.Diagnostics;
using System.Runtime.InteropServices;
using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R01
{
    private readonly record struct Sample(double Milliseconds, long Bytes, double Checksum);

    [Theory]
    [InlineData(10, false)]
    [InlineData(100, false)]
    [InlineData(100, true)]
    [Trait("Category", "XYRPerformance")]
    public void CompareSlotStorageWithReservedDictionary(int operations, bool distinct)
    {
        const int runs = 10000;
        var workload = new SlotWorkload(operations, distinct);
        IReadOnlyDictionary<string, XylValue>[] inputs = [Input(8), Input(2)];
        Func<IReadOnlyDictionary<string, XylValue>, double>[] modes =
            [workload.RunDictionary, workload.RunSlots];
        string[] names = ["A/预留字典", "B/固定槽位"];
        string label = $"{(distinct ? "独立" : "重复")}变量-{operations}";
        output.WriteLine($"[XYR/B04/R01/环境] {RuntimeInformation.FrameworkDescription} | " +
            $"{RuntimeInformation.ProcessArchitecture} | 服务端GC={System.Runtime.GCSettings.IsServerGC}");
        foreach (var mode in modes)
        {
            Assert.Equal(8 + operations * 3d, mode(inputs[0]));
            Assert.Equal(2 + operations * 3d, mode(inputs[1]));
            Assert.Equal(2000 * (5 + operations * 3d), Measure(mode, inputs, 2000).Checksum);
        }
        var samples = new Sample[2, 6];
        for (int round = 0; round < 6; round++)
        {
            for (int offset = 0; offset < 2; offset++)
            {
                int group = (round + offset) % 2;
                var sample = Measure(modes[group], inputs, runs);
                Assert.Equal(runs * (5 + operations * 3d), sample.Checksum);
                samples[group, round] = sample;
                output.WriteLine(FormattableString.Invariant(
                    $"[XYR/B04/R01/样本] {label} | {names[group]} | 轮={round + 1} | ms={sample.Milliseconds:F6} | B={sample.Bytes} | 校验={sample.Checksum}"));
            }
        }
        Report(label, names, samples, runs);
    }

    private static IReadOnlyDictionary<string, XylValue> Input(double value) =>
        new Dictionary<string, XylValue> { ["input"] = XylValue.FromNumber(value) };

    private static Sample Measure(Func<IReadOnlyDictionary<string, XylValue>, double> run,
        IReadOnlyDictionary<string, XylValue>[] inputs, int count)
    {
        double checksum = 0;
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < count; i++)
            checksum += run(inputs[i & 1]);
        return new(Stopwatch.GetElapsedTime(start).TotalMilliseconds,
            GC.GetAllocatedBytesForCurrentThread() - allocated, checksum);
    }

    private void Report(string label, string[] names, Sample[,] samples, int runs)
    {
        double[] times = new double[2];
        for (int group = 0; group < 2; group++)
        {
            var values = Enumerable.Range(0, 6).Select(round => samples[group, round]).ToArray();
            times[group] = Median(values.Select(value => value.Milliseconds));
            double bytes = Median(values.Select(value => (double)value.Bytes));
            output.WriteLine(FormattableString.Invariant(
                $"[XYR/B04/R01/汇总] {label} | {names[group]} | ns/次={times[group] * 1e6 / runs:F2} | B/次={bytes / runs:F2} | 中位ms={times[group]:F6}"));
        }
        output.WriteLine(FormattableString.Invariant(
            $"[XYR/B04/R01/对照] {label} | 字典/槽位耗时比={times[0] / times[1]:F3}x"));
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return (sorted[2] + sorted[3]) / 2;
    }
}