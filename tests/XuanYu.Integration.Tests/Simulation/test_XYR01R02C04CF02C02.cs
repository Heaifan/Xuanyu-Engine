using XuanYu.Editor.Timeline;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R02C04CF02C02
{
    [Fact]
    public void SimulationScrub_LeftEdgeReturnsPastOriginalWindowWithoutChangingLiveTick()
    {
        var window = new EditorTimelineWindow(30);
        window.SetLiveTick(2060);
        Assert.Equal(1160m, window.Start);
        decimal extent = window.NavigationExtent;
        window.ScrubAt(0);
        for (int i = 0; i < 30; i++) window.AdvanceScrubEdge(0, .033);
        Assert.Equal(0m, window.Start);
        Assert.Equal(0L, window.CursorTick);
        Assert.Equal(2060L, window.LiveTick);
        Assert.Equal(1800m, window.Span);
        Assert.Equal(extent, window.NavigationExtent);
        Assert.False(window.AdvanceScrubEdge(0, .033));
        window.ScrubAt(.5);
        Assert.Equal(900L, window.CursorTick);
        Assert.False(window.IsFollowing);
    }

    [Fact]
    public void SimulationScrub_RightEdgeExtendsWindowAndNormalPlaybackRecenters()
    {
        var window = new EditorTimelineWindow(30);
        window.SetLiveTick(600);
        window.ScrubAt(1);
        Assert.True(window.AdvanceScrubEdge(1, .033));
        Assert.Equal(59.4m, window.Start);
        Assert.Equal(1859L, window.CursorTick);
        Assert.Equal(600L, window.LiveTick);
        Assert.False(window.AdvanceScrubEdge(.5, .033));
        window.SetLiveTick(1859);
        window.TrackPlayback(null);
        Assert.Equal(.5, window.FractionAt(1859));
        Assert.Equal(1800m, window.Span);
    }

    [Fact]
    public void ExploredNavigationExtent_IsRetainedUntilExplicitFit()
    {
        var window = new EditorTimelineWindow(30);
        window.Pan(2);
        decimal extent = window.NavigationExtent;
        window.Pan(-2);
        Assert.Equal(extent, window.NavigationExtent);
        window.ScrollTo(1);
        Assert.Equal(extent - window.Span, window.Start);
        window.Fit();
        Assert.Equal(1800m, window.NavigationExtent);
    }

    [Fact]
    public void AnimationEdgeScroll_StopsAtBothEndsAndKeepsExistingCurvePadding()
    {
        Assert.Equal(0d, XyvAnimationEdgeScroll.Advance(.01, 2, 7, 0, .033));
        Assert.Equal(5d, XyvAnimationEdgeScroll.Advance(4.99, 2, 7, 1, .033));
        Assert.Equal(2d, XyvAnimationEdgeScroll.Advance(2, 2, 7, .5, .033));
        Assert.Equal(-.1, XyvAnimationEdgeScroll.Advance(-.1, 2, 7, 0, .033));
        Assert.Equal(5.1, XyvAnimationEdgeScroll.Advance(5.1, 2, 7, 1, .033));
        Assert.Equal(0d, XyvAnimationEdgeScroll.Advance(0, 7, 7, 1, .033));
    }
}