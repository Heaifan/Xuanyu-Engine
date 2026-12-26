using System.Diagnostics;
using Avalonia.Media;
using Xunit.Abstractions;
using Xunit;
using XuanYu.Editor.UI;

namespace XuanYu.Integration.Tests;

public sealed class test_EditorIconGeometry(ITestOutputHelper output)
{
    static test_EditorIconGeometry() => Avalonia.Skia.SkiaPlatform.Initialize();

    [Fact]
    public void RepeatedPaths_ReuseGeometry()
    {
        var first = EditorSvgGeometry.Parse(EditorIconPaths.Delete);
        Assert.Same(first, EditorSvgGeometry.Parse(EditorIconPaths.Delete));
        Assert.NotSame(first, EditorSvgGeometry.Parse(EditorIconPaths.Save));
    }

    [Fact]
    public void ComposedPaths_PreserveApprovedGeometry()
    {
        Assert.Equal("M8 2V14 M2 8H14", EditorIconPaths.Add);
        Assert.Equal("M10 2L18 10L10 18L2 10Z M15 19H23", EditorIconPaths.KeyDelete);
        Assert.StartsWith("M3 12V20H21V12", EditorIconPaths.Import);
        Assert.NotEqual(EditorIconPaths.Save, EditorIconPaths.SaveAs);
        Assert.True(EditorSvgGeometry.Parse(EditorIconPaths.SaveAs).Bounds.Width > 0);
        Assert.Equal(StreamGeometry.Parse(EditorIconPaths.Float).Bounds,
            EditorSvgGeometry.Parse(EditorIconPaths.Integer).Bounds);
    }

    [Fact]
    [Trait("Category", "XYUIPerformance")]
    public void RepeatedIconGeometry_CompareAllocationAndTime()
    {
        string[] paths = [EditorIconPaths.Delete, EditorIconPaths.Save,
            EditorIconPaths.Search, EditorIconPaths.Add, EditorIconPaths.Refresh];
        const int count = 10000;
        var baseline = new List<double>();
        var cached = new List<double>();
        for (int round = 0; round < 8; round++)
        {
            var a = Measure(StreamGeometry.Parse, paths, count);
            var b = Measure(EditorSvgGeometry.Parse, paths, count);
            Assert.Equal(a.Checksum, b.Checksum);
            if (round == 0) continue;
            baseline.Add(a.Bytes); cached.Add(b.Bytes);
            output.WriteLine(FormattableString.Invariant(
                $"[XYUI/R10] round={round} calls={count} baseline_ns={a.Ns:F2} cached_ns={b.Ns:F2} baseline_B={a.Bytes:F2} cached_B={b.Bytes:F2}"));
        }
        Assert.True(cached.Order().ElementAt(3) < baseline.Order().ElementAt(3));
    }

    private static (double Ns, double Bytes, double Checksum) Measure(
        Func<string, Geometry> parse, string[] paths, int count)
    {
        double checksum = 0;
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < count; i++)
            checksum += parse(paths[i % paths.Length]).Bounds.Width;
        long end = Stopwatch.GetTimestamp();
        return (Stopwatch.GetElapsedTime(start, end).TotalNanoseconds / count,
            (double)(GC.GetAllocatedBytesForCurrentThread() - bytes) / count, checksum);
    }
}
