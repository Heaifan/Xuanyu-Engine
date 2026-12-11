using System.Diagnostics;
using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R02
{
    private readonly record struct Sample(double Milliseconds, long Bytes, double Checksum);

    [Theory]
    [InlineData("基础算术", "x+y*3")]
    [InlineData("复合表达式", "(x+y*3)^2/(y+1)-x%3+sqrt(x)")]
    [InlineData("函数与分支", "if(x>5,clamp(x*y,0,10),max(x,y)+abs(-x))")]
    [Trait("Category", "XYRPerformance")]
    public void CompareExpressionExecution(string label, string source)
    {
        const int runs = 50000;
        const int warmup = 20000;
        var expression = XylExpression.Parse(source);
        var layout = Layout(source);
        var inputs = new[] { Inputs(8), Inputs(2) };
        var slots = inputs.Select(layout.Bind).ToArray();
        var compiled = XyrCompiledExpression.Compile(expression, layout);
        Func<int, XylValue>[] modes = [i => expression.Evaluate(inputs[i]), i => compiled(slots[i])];
        string[] names = ["A/真实XYL解释", "B/槽位+表达式编译"];
        for (int i = 0; i < inputs.Length; i++) AssertValue(modes[0](i), modes[1](i));
        double expected = Measure(modes[0], runs).Checksum;
        foreach (var mode in modes)
            Assert.Equal(Measure(modes[0], warmup).Checksum, Measure(mode, warmup).Checksum);
        double compileMs = MeasureCompile(expression, layout, slots[0]);
        var samples = new Sample[2, 6];
        for (int round = 0; round < 6; round++)
        {
            for (int offset = 0; offset < 2; offset++)
            {
                int group = (round + offset) % 2;
                var sample = Measure(modes[group], runs);
                Assert.Equal(expected, sample.Checksum);
                samples[group, round] = sample;
                output.WriteLine(FormattableString.Invariant(
                    $"[XYR/B04/R02/样本] {label} | {names[group]} | 轮={round + 1} | ms={sample.Milliseconds:F6} | B={sample.Bytes} | 校验={sample.Checksum:R}"));
            }
        }
        Report(label, names, samples, runs, compileMs);
    }

    private static Sample Measure(Func<int, XylValue> run, int count)
    {
        double checksum = 0;
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < count; i++) checksum += run(i & 1).AsNumber();
        return new(Stopwatch.GetElapsedTime(start).TotalMilliseconds,
            GC.GetAllocatedBytesForCurrentThread() - allocated, checksum);
    }

    private static double MeasureCompile(XylExpression expression, XyrVariableSlotLayout layout,
        XyrVariableSlots slots)
    {
        var samples = new double[6];
        for (int i = 0; i < samples.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            _ = XyrCompiledExpression.Compile(expression, layout)(slots);
            samples[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        return Median(samples);
    }

    private void Report(string label, string[] names, Sample[,] samples, int runs, double compileMs)
    {
        double[] times = new double[2];
        for (int group = 0; group < 2; group++)
        {
            var values = Enumerable.Range(0, 6).Select(round => samples[group, round]).ToArray();
            times[group] = Median(values.Select(value => value.Milliseconds));
            double bytes = Median(values.Select(value => (double)value.Bytes));
            output.WriteLine(FormattableString.Invariant(
                $"[XYR/B04/R02/汇总] {label} | {names[group]} | ns/次={times[group] * 1e6 / runs:F2} | B/次={bytes / runs:F2} | 中位ms={times[group]:F6}"));
        }
        double saving = (times[0] - times[1]) / runs;
        string payback = saving > 0 ? FormattableString.Invariant($"{Math.Ceiling(compileMs / saving):F0}") : "未回本";
        output.WriteLine(FormattableString.Invariant(
            $"[XYR/B04/R02/对照] {label} | 解释/编译={times[0] / times[1]:F3}x | 编译+首调ms={compileMs:F6} | 理论回本次数={payback}"));
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return (sorted[2] + sorted[3]) / 2;
    }
}