using Xunit;
using XuanYu.Editor.Pages;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R01C03Navigation
{
    [Theory]
    [InlineData(PageId.Project)]
    [InlineData(PageId.World)]
    [InlineData(PageId.Terrain)]
    [InlineData(PageId.Simulation)]
    [InlineData(PageId.Tools)]
    public void PlayAndStop_RouteToSimulationAndBack(PageId origin)
    {
        var wb = new Workbench(origin, use3D: true);
        var world = wb.World;
        wb.StartSimulation();
        Assert.Equal(PageId.Simulation, wb.CurrentId);
        Assert.NotSame(world, wb.Simulation.RunningWorld);
        wb.SetSimulationPaused(true);
        wb.StepSimulationOnce();
        Assert.Equal(1L, wb.Simulation.TickCount);
        wb.StopSimulation();
        Assert.Equal(origin, wb.CurrentId);
        Assert.Same(world, wb.World);
        Assert.Null(wb.Simulation.RunningWorld);
    }

    [Fact]
    public void ManualNavigation_DoesNotChangeTheReturnPageOrRuntimeWorld()
    {
        var wb = new Workbench(PageId.World, use3D: true);
        wb.StartSimulation();
        var runtime = wb.Simulation.RunningWorld;
        wb.SwitchTo(PageId.Tools);
        wb.AdvanceSimulationFrame(TimeSpan.FromSeconds(1));
        Assert.Equal(PageId.Tools, wb.CurrentId);
        Assert.Same(runtime, wb.Simulation.RunningWorld);
        Assert.Equal(30L, wb.Simulation.TickCount);
        wb.StopSimulation();
        Assert.Equal(PageId.World, wb.CurrentId);
        wb.SwitchTo(PageId.Simulation);
        wb.StartSimulation(); wb.StopSimulation();
        Assert.Equal(PageId.Simulation, wb.CurrentId);
    }
}