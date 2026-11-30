using Xunit;
using XuanYu.World.Zoc;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_E604AP04Golden
{
    [Theory]
    [InlineData(0, 48192, 45844, 0)]
    [InlineData(-340, 30304, 27956, 17888)]
    public void ActualBrowserSnapshot_MatchesGraphAndApproximateAreas(
        double offset, double first, double second, double overlap)
    {
        var p = new ZocProfile(112, 25, 2);
        var a = ZocBuilder.Build(P04GoldenPoints.First(), p);
        var b = ZocBuilder.Build(P04GoldenPoints.Second()
            .Select(q => new ZocPoint(q.X + offset, q.Y)).ToArray(), p);
        Assert.Equal(33, a.SourceCount);
        Assert.Equal(33, b.SourceCount);
        Assert.Equal(1, a.GraphComponents);
        Assert.Equal(1, b.GraphComponents);
        var c = ZocComparison.Compare(a.Mask, b.Mask);
        Near(first, c.FirstOnly.Area);
        Near(second, c.SecondOnly.Area);
        Near(overlap, c.Overlap.Area);
    }

    private static void Near(double expected, double actual)
    {
        // Canvas 50% alpha 阈值与 CPU 中心采样在轮廓处并不逐像素等价。
        if (expected == 0) Assert.Equal(0d, actual);
        else Assert.InRange(actual, expected * .98, expected * 1.02);
    }
}