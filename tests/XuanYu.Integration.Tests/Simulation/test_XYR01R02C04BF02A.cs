using XuanYu.Editor.Timeline;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R02C04BF02A
{
    [Fact]
    public void AnimationMinorTicks_KeepMajorTicksAndSnapTargetsUnchanged()
    {
        var major = XyvTimeInput.Ticks(0, 2, 400).ToArray();
        var minor = EditorTimeRuler.MinorTicks(0, 2, 400).ToArray();
        Assert.Equal(new[] { 0d, .5, 1d, 1.5, 2d }, major);
        Assert.Equal(16, minor.Length);
        Assert.All(minor, t => Assert.DoesNotContain(major, m => Math.Abs(m - t) < 1e-8));
        Assert.Equal(.5, XyvTimeInput.Snap(.49, true, .005, major, []));
    }

    [Fact]
    public void SimulationMinorTicks_UseIntegerTickLattice()
    {
        var window = new EditorTimelineWindow(30);
        long[] major = window.RulerTicks(600).ToArray();
        long[] minor = window.MinorRulerTicks(600).ToArray();
        Assert.Equal(Enumerable.Range(0, 7).Select(n => 300L * n), major);
        Assert.Equal(24, minor.Length);
        Assert.All(minor, t =>
        {
            Assert.Equal(0L, t % 60);
            Assert.DoesNotContain(t, major);
            Assert.InRange(window.FractionAt(t), 0d, 1d);
        });
    }

    [Fact]
    public void SimulationMinorTicks_DoNotProduceFractionalTicksAtMaximumZoom()
    {
        var window = new EditorTimelineWindow(30);
        window.Zoom(.000001, .5);
        Assert.Equal(1m, window.Span);
        Assert.Empty(window.MinorRulerTicks(800));
    }

    [Fact]
    public void DenseAnimationRuler_OmitsUnreadableMinorTicks()
    {
        Assert.Empty(EditorTimeRuler.MinorTicks(0, 1, 20));
    }
}