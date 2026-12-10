using XuanYu.Editor.Pages;
using XuanYu.Editor.Timeline;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R02C04B
{
    [Fact]
    public void ActualWorkbenchTime_UpdatesTimelineWithoutChangingWorldTime()
    {
        var wb = new Workbench(PageId.World, use3D: true);
        var binding = new EditorSimulationTimeline();
        wb.StartSimulation();
        Assert.True(binding.Refresh(wb.Simulation));
        var window = binding.Window;
        wb.AdvanceSimulationFrame(TimeSpan.FromSeconds(1));
        Assert.True(binding.Refresh(wb.Simulation));
        Assert.Equal(30L, window.CursorTick);
        window.Locate(600);
        wb.SetSimulationPaused(true);
        wb.StepSimulationOnce();
        Assert.True(binding.Refresh(wb.Simulation));
        Assert.Equal(31L, window.LiveTick);
        Assert.Equal(600L, window.CursorTick);
        Assert.Equal(31L, wb.Simulation.TickCount);
        Assert.False(binding.Refresh(wb.Simulation));
        window.Follow();
        wb.SetSimulationSpeed(2m); wb.SetSimulationPaused(false);
        wb.AdvanceSimulationFrame(TimeSpan.FromSeconds(1));
        binding.Refresh(wb.Simulation);
        Assert.Equal(91L, window.CursorTick);
    }

    [Fact]
    public void StopAndRestart_ResetTimelineButNavigationKeepsBrowsing()
    {
        var wb = new Workbench(PageId.World, use3D: true);
        var binding = new EditorSimulationTimeline();
        wb.StartSimulation(); binding.Refresh(wb.Simulation);
        var first = binding.Window;
        first.Locate(1234);
        wb.SwitchTo(PageId.Tools);
        wb.AdvanceSimulationFrame(TimeSpan.FromSeconds(1));
        binding.Refresh(wb.Simulation);
        Assert.Same(first, binding.Window);
        Assert.Equal(1234L, first.CursorTick);
        wb.StopSimulation(); binding.Refresh(wb.Simulation);
        Assert.NotSame(first, binding.Window);
        Assert.Equal(0L, binding.Window.LiveTick);
        Assert.True(binding.Window.IsFollowing);
        var stopped = binding.Window;
        wb.StartSimulation(); binding.Refresh(wb.Simulation);
        Assert.NotSame(stopped, binding.Window);
        Assert.Equal(0L, binding.Window.CursorTick);
    }
}