using XuanYu.Editor.Timeline;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R02C04C
{
    [Fact]
    public void SnapshotTracksRealQueueMutationsAndDispatch()
    {
        var session = new SimulationSession(new WorldScene());
        var view = new EditorSimulationEvents(); session.Start();
        Assert.True(view.Refresh(session));
        var queue = session.EventQueue;
        long later = queue.ScheduleAt(5, null, "后到");
        long first = queue.ScheduleAt(2, null, 42);
        long same = queue.ScheduleAt(2, null, "同刻");
        Assert.True(view.Refresh(session));
        Assert.Equal(new[] { first, same, later }, view.All.Select(e => e.Id));
        var old = queue.GetScheduledEvents();
        Assert.False(view.Refresh(session));
        Assert.True(queue.Reschedule(later, 1));
        Assert.True(queue.Cancel(same));
        Assert.True(view.Refresh(session));
        Assert.Equal(new[] { later, first }, view.All.Select(e => e.Id));
        Assert.Equal(5L, old[^1].DueTick);
        var received = new List<string>();
        using var sub = session.EventBus.Subscribe<string>(e => received.Add(e.Data));
        session.Step(); Assert.True(view.Refresh(session));
        Assert.Equal("后到", Assert.Single(received));
        Assert.Equal(first, Assert.Single(view.All).Id);
        session.Step(); Assert.True(view.Refresh(session)); Assert.Empty(view.All);
    }

    [Fact]
    public void FilterAndPayloadUseActualMetadataAndResetOnRestart()
    {
        var session = new SimulationSession(new WorldScene()); session.Start();
        var view = new EditorSimulationEvents(); var source = Guid.NewGuid();
        long id = session.EventQueue.ScheduleAt(8, source, "真实数据");
        session.EventQueue.ScheduleAt(9, null, 7);
        view.Refresh(session);
        view.SetFilter("String", source.ToString());
        Assert.Equal(id, Assert.Single(view.Visible).Id);
        Assert.True(view.TryDescribePayload(id, out string json));
        Assert.Equal("真实数据", System.Text.Json.JsonSerializer.Deserialize<string>(json));
        view.SetFilter("Int32", source.ToString()); Assert.Empty(view.Visible);
        view.SetFilter("", ""); Assert.Equal(2, view.Visible.Count);
        session.Stop(); Assert.True(view.Refresh(session)); Assert.Empty(view.All);
        Assert.False(view.TryDescribePayload(id, out _));
        session.Start(); session.EventQueue.ScheduleAt(10, null, 99);
        Assert.True(view.Refresh(session)); Assert.Equal(10L, Assert.Single(view.All).DueTick);
    }

    [Fact]
    public void FutureEventsExtendFitWithoutMovingLiveTime()
    {
        var session = new SimulationSession(new WorldScene()); session.Start();
        var view = new EditorSimulationEvents(); var time = new EditorTimelineWindow(30);
        long id = session.EventQueue.ScheduleAt(3600, null, 1);
        view.Refresh(session); time.SetContentEnd(view.LastDueTick); time.Fit();
        Assert.Equal(3600m, time.Span);
        time.Locate(3600); Assert.Equal(0L, session.TickCount);
        Assert.True(session.EventQueue.Cancel(id)); view.Refresh(session);
        time.Follow(); time.SetContentEnd(view.LastDueTick); time.Fit();
        Assert.Equal(1800m, time.Span);
    }
}