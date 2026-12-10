using XuanYu.Editor.Timeline;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R02C04CF02C01
{
    [Fact]
    public void SimulationPlayback_RecentersBeyondOriginalWindowAndRetainsZoom()
    {
        var window = new EditorTimelineWindow(30);
        window.SetLiveTick(300);
        Assert.Equal(0m, window.Start);
        window.Locate(1694);
        window.SetLiveTick(1694);
        Assert.True(window.TrackPlayback(null));
        Assert.True(window.IsFollowing);
        window.SetLiveTick(1895);
        window.TrackPlayback(null);
        Assert.Equal(995m, window.Start);
        Assert.Equal(1800m, window.Span);
        Assert.Equal(.5, window.FractionAt(window.CursorTick));
        Assert.Equal(1895L, window.CursorTick);
        Assert.Equal(2795m, window.NavigationExtent);
        window.Zoom(.5, .5);
        window.SetLiveTick(1900);
        window.TrackPlayback(null);
        Assert.Equal(900m, window.Span);
        Assert.Equal(.5, window.FractionAt(1900));
    }

    [Fact]
    public void Browsing_PreservesTargetUntilPlaybackResumes()
    {
        var window = new EditorTimelineWindow(30);
        window.SetLiveTick(1895); window.Locate(1800);
        window.SetLiveTick(1896);
        Assert.Equal(1800L, window.CursorTick);
        Assert.False(window.IsFollowing);
        window.SetLiveTick(1800); window.TrackPlayback(null);
        Assert.Equal(.5, window.FractionAt(1800));
        Assert.True(window.IsFollowing);
    }

    [Theory]
    [InlineData(0, 2, 7, 0)]
    [InlineData(3, 2, 7, 2)]
    [InlineData(7, 2, 7, 5)]
    [InlineData(3, 7, 7, 0)]
    public void FiniteAnimationFollow_CentersWithoutExtendingDuration(double position, double span, double duration, double start)
        => Assert.Equal(start, EditorTimelineFollow.CenteredStart(position, span, duration - span));

    [Fact]
    public void RescheduledAppointment_OutsideWindowRemainsQueuedAndFitRevealsIt()
    {
        var session = new SimulationSession(new WorldScene()); session.Start();
        var queue = session.EventQueue;
        long id = queue.ScheduleAt(45 * 30, null, "改期");
        using var move = session.EventBus.Subscribe<int>(_ => Assert.True(queue.Reschedule(id, 90 * 30)));
        queue.ScheduleAt(10 * 30, null, 1);
        for (int i = 0; i < 12 * 30; i++) session.Step();
        var events = new EditorSimulationEvents(); events.Refresh(session);
        Assert.Equal(2700L, Assert.Single(events.All).DueTick);
        var window = new EditorTimelineWindow(30); window.SetLiveTick(session.TickCount);
        window.SetContentEnd(events.LastDueTick);
        Assert.True(window.FractionAt(2700) > 1);
        window.Fit(); Assert.Equal(1d, window.FractionAt(2700));
        Assert.Equal(360L, session.TickCount);
        var received = new List<long>();
        using var sub = session.EventBus.Subscribe<string>(e => received.Add(e.Tick));
        for (int i = 360; i < 2700; i++) session.Step();
        Assert.Equal(2700L, Assert.Single(received));
    }
}