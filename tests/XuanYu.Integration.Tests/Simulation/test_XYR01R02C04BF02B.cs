using Xunit;
using XuanYu.Editor.Timeline;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R02C04BF02B
{
    [Fact]
    public void ScrollAndFit_DoNotChangeSimulationOrCursor()
    {
        var window = new EditorTimelineWindow(30);
        window.SetLiveTick(3600);
        window.Locate(900);
        window.Zoom(.5, .5);
        decimal span = window.Span;
        window.ScrollTo(1);
        Assert.Equal(span, window.Span);
        Assert.Equal(3600L, window.LiveTick);
        Assert.Equal(900L, window.CursorTick);
        Assert.False(window.IsFollowing);
        window.Fit();
        Assert.Equal(0m, window.Start);
        Assert.Equal(3600m, window.Span);
        Assert.Equal(900L, window.CursorTick);
        window.Follow();
        Assert.Equal(3600L, window.CursorTick);
    }
    [Fact]
    public void ScrollBackAndForth_RetainsExploredExtent()
    {
        var window = new EditorTimelineWindow(30);
        window.Pan(3);
        decimal right = window.Start;
        window.ScrollTo(0);
        Assert.Equal(0m, window.Start);
        window.ScrollTo(1);
        Assert.Equal(right, window.Start);
    }
}