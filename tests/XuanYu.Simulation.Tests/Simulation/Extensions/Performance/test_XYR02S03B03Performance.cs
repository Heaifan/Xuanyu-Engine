using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02S03B03Performance(ITestOutputHelper output)
{
    private const int Rounds = 128;
    private sealed record Mode(string Name, Func<double> Run, Action Reset, Func<double>? Final = null);
    private readonly record struct Sample(double Ns, double Bytes, double Checksum);

    private void Compare(string workload, Mode[] modes, int count, int warmup,
        Func<int, double> expectedSum, Func<int, double>? expectedFinal = null)
    {
        foreach (var mode in modes)
            Check(mode, Measure(mode, warmup), warmup, expectedSum, expectedFinal);
        var samples = modes.Select(_ => new List<Sample>(Rounds)).ToArray();
        for (int round = 0; round < Rounds; round++)
            for (int offset = 0; offset < modes.Length; offset++)
            {
                int index = (round + offset) % modes.Length;
                var sample = Measure(modes[index], count);
                Check(modes[index], sample, count, expectedSum, expectedFinal);
                samples[index].Add(sample);
            }
        for (int i = 0; i < modes.Length; i++) Report(workload, modes[i].Name, count, samples[i]);
    }

    private static Sample Measure(Mode mode, int count)
    {
        mode.Reset();
        double checksum = 0;
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < count; i++) checksum += mode.Run();
        long end = Stopwatch.GetTimestamp();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
        return new(Stopwatch.GetElapsedTime(start, end).TotalNanoseconds / count,
            (double)allocated / count, checksum);
    }

    private static void Check(Mode mode, Sample sample, int count, Func<int, double> expectedSum,
        Func<int, double>? expectedFinal)
    {
        Assert.Equal(expectedSum(count), sample.Checksum);
        if (expectedFinal is not null) Assert.Equal(expectedFinal(count), mode.Final!());
    }

    private void Report(string workload, string mode, int count, List<Sample> samples)
    {
        var times = samples.Select(s => s.Ns).Order().ToArray();
        var bytes = samples.Select(s => s.Bytes).Order().ToArray();
        output.WriteLine(FormattableString.Invariant(
            $"[XYR/B03-C] {workload} | {mode} | batches={Rounds} | calls/batch={count} | P50_ns={Quantile(times, .50):F2} | P95_ns={Quantile(times, .95):F2} | P99_ns={Quantile(times, .99):F2} | B/call={Quantile(bytes, .50):F2} | checksum={samples[0].Checksum:R}"));
    }

    private static double Quantile(double[] sorted, double p) => sorted[(int)Math.Ceiling(p * sorted.Length) - 1];
    private static double GrowthSum(int count) => 10d * count + 3d * count * (count + 1) / 2;
    private static double GrowthFinal(int count) => 10d + 3d * count;
}