using XuanYu.Editor.Pages;
using XuanYu.Editor.Timeline;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R02C04CF02B03
{
    [Fact]
    public void WorkbenchRestoreKeepsWorldBindingAndSupportsFilteredEventNavigation()
    {
        var wb = new Workbench(PageId.World, use3D: true);
        var session = wb.Simulation;
        wb.StartSimulation();
        var world = session.RunningWorld!;
        var binding = new EditorSimulationTimeline(); binding.Refresh(session);
        var window = binding.Window;
        var queue = session.EventQueue;
        queue.ScheduleAt(2, null, 42);
        queue.ScheduleAt(3, null, "历史");
        queue.ScheduleAt(9, null, "预约");
        Assert.Equal(5L, wb.AdvanceSimulationToward(5, 30));
        var events = new EditorSimulationEvents(); events.Refresh(session);
        events.SetFilter("String", "");
        Assert.Equal(3L, events.FindEventTick(5, false, session.OldestHistoryTick));
        Assert.Equal(9L, events.FindEventTick(5, true, session.OldestHistoryTick));
        Assert.Null(events.FindEventTick(3, false, session.OldestHistoryTick));
        wb.SetSimulationPaused(true); binding.Refresh(session); window.Locate(1);
        Assert.True(wb.TryRestoreSimulationTick(1));
        Assert.True(binding.Refresh(session)); Assert.Same(window, binding.Window);
        Assert.Same(world, session.RunningWorld); Assert.Equal(1L, window.LiveTick);
        Assert.True(events.Refresh(session)); Assert.Empty(events.VisibleHistory);
        Assert.Equal(3L, events.FindEventTick(1, true, session.OldestHistoryTick));
        wb.SetSimulationPaused(false);
        Assert.Equal(4L, wb.AdvanceSimulationToward(5, 30));
        Assert.True(events.Refresh(session)); Assert.Single(events.VisibleHistory);
        wb.StopSimulation(); Assert.Null(session.OldestHistoryTick);
    }
}