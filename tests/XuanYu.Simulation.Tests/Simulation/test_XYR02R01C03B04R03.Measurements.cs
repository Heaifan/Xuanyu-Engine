using System.Diagnostics;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R03
{
    private readonly record struct Sample(double Ms, long Bytes, double Checksum);

    [Fact]
    [Trait("Category", "XYRPerformance")]
    public void CompareCompleteMechanisms()
    {
        foreach (var item in Workloads()) Compare(item);
    }

    private void Compare(Workload item)
    {
        var contexts = new[] { Context(8), Context(2) };
        var interpreted = Interpret(item.Steps);
        var compiled = XyrCompiledWorkflowCompiler.Compile(item.Steps);
        foreach (var context in contexts)
        {
            var expected = item.Native(context);
            AssertSame(expected, interpreted.Execute(context));
            AssertSame(expected, compiled.Execute(context));
            AssertSame(expected, compiled.ExecuteTraced(context, new XyrWorkflowTrace()));
        }
        Func<XyrMechanismContext, XyrMechanismResult>[] modes =
            [item.Native, interpreted.Execute, compiled.Execute];
        int warmup = 20000;
        double checksum = Measure(modes[0], contexts, warmup).Checksum;
        foreach (var mode in modes) Assert.Equal(checksum, Measure(mode, contexts, warmup).Checksum);
        var expectedSum = Measure(modes[0], contexts, item.Runs).Checksum;
        var samples = new List<Sample>[] { [], [], [] };
        for (int round = 0; round < 6; round++)
            for (int offset = 0; offset < 3; offset++)
            {
                int group = (round + offset) % 3;
                var sample = Measure(modes[group], contexts, item.Runs);
                Assert.Equal(expectedSum, sample.Checksum);
                samples[group].Add(sample);
                output.WriteLine(FormattableString.Invariant(
                    $"[XYR/B04/R03/样本] {item.Name} | 组={group} | 轮={round + 1} | ms={sample.Ms:F6} | B={sample.Bytes} | 校验={sample.Checksum}"));
            }
        Report(item, samples, MeasurePreparation(item, contexts[0]));
    }

    private static Sample Measure(Func<XyrMechanismContext, XyrMechanismResult> run,
        XyrMechanismContext[] contexts, int count)
    {
        double checksum = 0;
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < count; i++) checksum += run(contexts[i & 1]).Outputs["result"].AsNumber();
        return new(Stopwatch.GetElapsedTime(start).TotalMilliseconds,
            GC.GetAllocatedBytesForCurrentThread() - bytes, checksum);
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
    }
}