using XuanYu.Editor.Timeline;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R02C04A
{
    [Fact]
    public void SecondsLabel_FormatsRealTickAndTargetWithoutTruncation()
    {
        var view = new EditorTimelineWindow(30);
        view.SetLiveTick(162); view.Locate(51);
        Assert.Equal("5.400s", view.SecondsLabel(view.LiveTick, precise: true));
        Assert.Equal("1.700s", view.SecondsLabel(view.CursorTick, precise: true));
        Assert.Equal("10s", view.SecondsLabel(300));
        Assert.Equal("0.033333s", view.SecondsLabel(1));
        Assert.Equal(162L, view.LiveTick);
    }

    [Fact]
    public void AnimationRuler_KeepsOriginalTicks()
    {
        Assert.Equal(new[] { 0d, .5, 1, 1.5, 2 }, XyvTimeInput.Ticks(0, 2, 400));
        Assert.Equal(new[] { .1, .5, 1, 1.5, 2.1 }, XyvTimeInput.Ticks(.1, 2, 400));
    }

    [Fact]
    public void FollowAndBrowse_KeepLiveAndCursorIndependent()
    {
        var view = new EditorTimelineWindow(30);
        view.SetLiveTick(3000);
        Assert.Equal(3000L, view.CursorTick);
        Assert.InRange(view.FractionAt(3000), 0d, 1d);
        view.Locate(45); view.SetLiveTick(3100);
        Assert.False(view.IsFollowing);
        Assert.Equal(45L, view.CursorTick);
        Assert.Equal(3100L, view.LiveTick);
        view.Follow();
        Assert.True(view.IsFollowing);
        Assert.Equal(3100L, view.CursorTick);
    }

    [Fact]
    public void ZoomPreservesAnchorAndPanDoesNotMoveCursor()
    {
        var view = new EditorTimelineWindow(30);
        long anchor = view.TickAt(.5);
        view.Zoom(.5, .5);
        Assert.Equal(anchor, view.TickAt(.5));
        decimal start = view.Start;
        view.Pan(.5);
        Assert.Equal(start + view.Span / 2, view.Start);
        Assert.Equal(0L, view.CursorTick);
        Assert.False(view.IsFollowing);
        view.Pan(-10);
        Assert.Equal(0m, view.Start);
    }

    [Fact]
    public void SingleTickAndLongDuration_UseBoundedIntegerRuler()
    {
        var view = new EditorTimelineWindow(30);
        view.Locate(3_000_000_000);
        view.Zoom(.00000001, .5);
        Assert.Equal(1m, view.Span);
        Assert.Equal(1L, view.TickAt(1) - view.TickAt(0));
        Assert.NotEmpty(view.RulerTicks(800));
        view.Zoom(1e9, .5);
        var ticks = view.RulerTicks(800).ToArray();
        Assert.InRange(ticks.Length, 1, 12);
        Assert.Equal(ticks.Order().Distinct(), ticks);
        Assert.All(ticks, t => Assert.InRange(view.FractionAt(t), 0d, 1d));
    }

    [Theory]
    [InlineData("Tick 123", 123L)]
    [InlineData("123", 123L)]
    [InlineData("00:01:00", 1800L)]
    [InlineData("1.00:00:00", 2592000L)]
    public void ExactLocation_ParsesTickOrElapsedTime(string text, long tick)
    {
        var view = new EditorTimelineWindow(30);
        Assert.True(view.TryLocate(text));
        Assert.Equal(tick, view.CursorTick);
        Assert.Equal(0L, view.LiveTick);
        Assert.False(view.TryLocate("-1"));
        Assert.False(view.TryLocate("bad"));
        Assert.Equal(tick, view.CursorTick);
    }
}