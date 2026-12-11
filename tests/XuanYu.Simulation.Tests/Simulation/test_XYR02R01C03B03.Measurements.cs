using System.Diagnostics;
using System.Runtime.InteropServices;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B03
{
    private readonly record struct Measurement(double Milliseconds, long Bytes, double Checksum);

    [Fact]
    [Trait("Category", "XYRPerformance")]
    public void ComparePrecompiledWorkflowWithNativeCSharp()
    {
        var contexts = new[] { Context(8), Context(2) };
        var program = CreateProgram();
        string[] names = ["A/原生C#", "B/XYR无追踪", "C/XYR有追踪"];
        Func<XyrMechanismContext, XyrMechanismResult>[] modes =
            [Native, program.Execute, context => program.ExecuteTraced(context, new XyrWorkflowTrace())];
        foreach (var mode in modes)
        {
            AssertResult(16, mode(contexts[0])); AssertResult(3, mode(contexts[1]));
            Assert.Equal(190000d, Measure(mode, contexts, 20000).Checksum);
        }
        output.WriteLine($"[XYR/性能] {RuntimeInformation.FrameworkDescription} | {RuntimeInformation.OSDescription} | " +
            $"{RuntimeInformation.ProcessArchitecture} | 逻辑处理器={Environment.ProcessorCount} | 服务端GC={System.Runtime.GCSettings.IsServerGC}");
        output.WriteLine("[XYR/性能] 预热=20000/组，正式=3轮/规模，输入=8/2交替，编译与调度不计时，断点关闭。");
        foreach (int count in new[] { 1000, 10000, 100000 }) CompareScale(count, names, modes, contexts);
    }

    private void CompareScale(int count, string[] names,
        Func<XyrMechanismContext, XyrMechanismResult>[] modes, XyrMechanismContext[] contexts)
    {
        var samples = new Measurement[modes.Length, 3];
        for (int round = 0; round < 3; round++)
        {
            for (int offset = 0; offset < modes.Length; offset++)
            {
                int group = (offset + round) % modes.Length;
                var sample = Measure(modes[group], contexts, count);
                Assert.Equal(count / 2d * 19, sample.Checksum);
                samples[group, round] = sample;
                output.WriteLine(FormattableString.Invariant($"[XYR/性能/样本] 次数={count}，轮次={round + 1}，组={names[group]}，耗时={sample.Milliseconds:F6} ms，分配={sample.Bytes} B，校验和={sample.Checksum}"));
            }
        }
        double[] times = Enumerable.Range(0, modes.Length).Select(group =>
            Enumerable.Range(0, 3).Select(round => samples[group, round].Milliseconds).OrderBy(v => v).ElementAt(1)).ToArray();
        for (int group = 0; group < modes.Length; group++)
        {
            long bytes = Enumerable.Range(0, 3).Select(round => samples[group, round].Bytes).OrderBy(v => v).ElementAt(1);
            output.WriteLine(FormattableString.Invariant($"[XYR/性能/汇总] 次数={count}，组={names[group]}，中位={times[group]:F6} ms，单次={times[group] * 1000000 / count:F2} ns，单次分配={bytes / (double)count:F2} B，相对原生={times[group] / times[0]:F3}x"));
        }
        output.WriteLine(FormattableString.Invariant($"[XYR/性能/追踪] 次数={count}，相对无追踪={times[2] / times[1]:F3}x"));
    }

    private static Measurement Measure(Func<XyrMechanismContext, XyrMechanismResult> run,
        XyrMechanismContext[] contexts, int count)
    {
        double checksum = 0;
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < count; i++) checksum += run(contexts[i & 1]).Outputs["result"].AsNumber();
        double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        return new(elapsed, GC.GetAllocatedBytesForCurrentThread() - allocated, checksum);
    }

    private static void AssertResult(double expected, XyrMechanismResult result)
    {
        Assert.Single(result.Outputs);
        Assert.Equal(expected, result.Outputs["result"].AsNumber());
    }
}