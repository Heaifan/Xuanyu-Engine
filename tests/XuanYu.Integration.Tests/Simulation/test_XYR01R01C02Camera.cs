using System.Numerics;
using Xunit;
using XuanYu.Editor.Camera;
using XuanYu.Editor.Pages;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R01C02Camera
{
    [Fact]
    public void Camera_UsesHostTimeAtAllSpeedsAndWhilePaused()
    {
        var wb = new Workbench(use3D: true);
        wb.StartSimulation();
        wb.SetGameCameraKey(GameCameraKey.Forward, true);
        Vector3 start = wb.ActiveCamera!.Target;
        wb.AdvanceSimulationFrame(TimeSpan.FromSeconds(1));
        Vector3 normal = wb.ActiveCamera!.Target;
        Assert.Equal(30L, wb.Simulation.TickCount);
        wb.SetSimulationSpeed(5m);
        wb.AdvanceSimulationFrame(TimeSpan.FromSeconds(1));
        Vector3 fast = wb.ActiveCamera!.Target;
        Assert.Equal(180L, wb.Simulation.TickCount);
        wb.SetSimulationPaused(true);
        wb.AdvanceSimulationFrame(TimeSpan.FromSeconds(1));
        Vector3 paused = wb.ActiveCamera!.Target;
        Assert.Equal(180L, wb.Simulation.TickCount);
        foreach (float distance in new[] { Vector3.Distance(start, normal),
            Vector3.Distance(normal, fast), Vector3.Distance(fast, paused) })
            Assert.InRange(distance, 3.999f, 4.001f);
        wb.StepSimulationOnce();
        Assert.Equal(181L, wb.Simulation.TickCount);
        Assert.Equal(paused, wb.ActiveCamera!.Target);
        wb.StopSimulation();
    }
}