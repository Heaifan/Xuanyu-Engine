using XuanYu.Editor.Pages;
using XuanYu.Editor.Timeline;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R02C04CF02B02
{
    [Fact]
    public void ForwardSeek_ExecutesEveryTickAndDispatchesEventsWithoutOvershoot()
    {
        var wb = new Workbench(PageId.World, use3D: true);
        var ticks = new List<long>();
        wb.Simulation.RegisterMechanism("seek-test", 1, 0, context => ticks.Add(context.Tick));
        wb.StartSimulation();
        var session = wb.Simulation;
        var received = new List<int>();
        using var sub = session.EventBus.Subscribe<int>(e => received.Add(e.Data));
        session.EventQueue.ScheduleAt(2, null, 2);
        session.EventQueue.ScheduleAt(7, null, 7);
        session.EventQueue.ScheduleAt(8, null, 8);
        Assert.Equal(4L, wb.AdvanceSimulationToward(7, 4));
        Assert.Equal(4L, session.TickCount);
        Assert.Equal(new[] { 2 }, received);
        Assert.Equal(3L, wb.AdvanceSimulationToward(7, 4));
        Assert.Equal(7L, session.TickCount);
        Assert.Equal(new[] { 2, 7 }, received);
        Assert.Equal(Enumerable.Range(1, 7).Select(i => (long)i), ticks);
        Assert.Equal(0L, wb.AdvanceSimulationToward(3, 4));
        Assert.Equal(0L, wb.AdvanceSimulationToward(7, 4));
        wb.AdvanceSimulationTick();
        Assert.Equal(8L, session.TickCount);
        Assert.Equal(new[] { 2, 7, 8 }, received);
    }

    [Fact]
    public void PausedSeek_DoesNotAdvanceUntilResumed()
    {
        var wb = new Workbench(PageId.World, use3D: true);
        wb.StartSimulation(); wb.SetSimulationPaused(true);
        Assert.Equal(0L, wb.AdvanceSimulationToward(20, 5));
        Assert.Equal(0L, wb.Simulation.TickCount);
        wb.SetSimulationPaused(false);
        Assert.Equal(5L, wb.AdvanceSimulationToward(20, 5));
        wb.SetSimulationPaused(true);
        Assert.Equal(0L, wb.AdvanceSimulationToward(20, 5));
        Assert.Equal(5L, wb.Simulation.TickCount);
    }

    [Fact]
    public void BlueCursor_TracksTargetDuringSeekAndLiveDuringPlayback()
    {
        var window = new EditorTimelineWindow(30);
        window.SetLiveTick(127); window.Locate(58);
        Assert.Equal(58L, window.CursorTick);
        Assert.Equal(127L, window.LiveTick);
        window.Locate(360);
        window.SetLiveTick(157);
        window.TrackPlayback(360);
        Assert.Equal(360L, window.CursorTick);
        Assert.Equal(157L, window.LiveTick);
        window.SetLiveTick(360); window.TrackPlayback(null);
        Assert.Equal(window.LiveTick, window.CursorTick);
        window.SetLiveTick(361); window.TrackPlayback(null);
        Assert.Equal(361L, window.CursorTick);
        Assert.True(window.IsFollowing);
    }

    [Theory]
    [InlineData("12s", 360L)]
    [InlineData("1.933s", 58L)]
    [InlineData("0.033s", 1L)]
    [InlineData("123", 123L)]
    public void ExactTimeInput_ParsesSecondsWithoutChangingTickSyntax(string input, long expected)
    {
        var window = new EditorTimelineWindow(30);
        Assert.True(window.TryLocate(input));
        Assert.Equal(expected, window.CursorTick);
        Assert.Equal(0L, window.LiveTick);
        Assert.False(window.TryLocate("-1s"));
        Assert.Equal(expected, window.CursorTick);
    }
}