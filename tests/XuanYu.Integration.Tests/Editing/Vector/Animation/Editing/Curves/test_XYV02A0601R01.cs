using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYV02A0601R01
{
    [Theory]
    [InlineData(0, 1, 7, 1, 1, 1)]
    [InlineData(3, 2, 7, 0, 1, 1)]
    [InlineData(3, 2, 7, .5, 1, 3)]
    [InlineData(4.9, 2, 7, 1, 1, 5)]
    [InlineData(.1, 2, 7, 0, 1, 0)]
    [InlineData(0, 7, 7, 1, 1, 0)]
    [InlineData(-.4, 2, 7, 0, 1, -.4)]
    [InlineData(5.4, 2, 7, 1, 1, 5.4)]
    public void EdgeScrollAdvancesAndStopsAtBounds(double start, double span, double duration,
        double fraction, double elapsed, double expected)
    {
        Assert.Equal(expected, XyvAnimationEdgeScroll.Advance(start, span, duration, fraction, elapsed), 9);
    }
    [Fact]
    public void HeldPointerReachesBothEndsAndCenterDoesNotMove()
    {
        double start = 0;
        for (int i = 0; i < 400; i++) start = XyvAnimationEdgeScroll.Advance(start, 2, 7, 1, .033);
        Assert.Equal(5d, start);
        Assert.Equal(start, XyvAnimationEdgeScroll.Advance(start, 2, 7, .5, .033));
        for (int i = 0; i < 400; i++) start = XyvAnimationEdgeScroll.Advance(start, 2, 7, 0, .033);
        Assert.Equal(0d, start);
    }
    [Fact]
    public void EdgeSpeedIncreasesTowardBoundary()
    {
        double near = XyvAnimationEdgeScroll.Advance(2, 2, 7, .97, 1);
        double far = XyvAnimationEdgeScroll.Advance(2, 2, 7, 1, 1);
        Assert.InRange(near, 2.9, 3.1); Assert.True(far > near);
    }
}