using XuanYu.Core.Xyl;
using XuanYu.Editor.Pages;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR01R04C03Trace
{
    [Fact]
    public void WorkbenchTrace_IsOptInAndSurvivesRestartWithoutDuplicateLogs()
    {
        var wb = new Workbench();
        const string entry = "[XYR/机制] Tick 1 | 探针 | 执行完成 | value=2.5";
        wb.Simulation.RegisterMechanism(new XyrMechanismDefinition("探针"), 1, 0, _ =>
            new XyrMechanismResult(new Dictionary<string, XylValue> { ["value"] = XylValue.FromNumber(2.5) }));
        Assert.False(wb.SimulationMechanismTracing);
        wb.StartSimulation(); wb.AdvanceSimulationTick();
        Assert.DoesNotContain(wb.Log.Items, item => item.Contains(entry, StringComparison.Ordinal));
        wb.StopSimulation();
        wb.SetSimulationMechanismTracing(true);
        wb.StartSimulation(); wb.AdvanceSimulationTick(); wb.StopSimulation();
        wb.StartSimulation(); wb.AdvanceSimulationTick();
        Assert.Equal(2, wb.Log.Items.Count(item => item.Contains(entry, StringComparison.Ordinal)));
        wb.SetSimulationMechanismTracing(false); wb.AdvanceSimulationTick();
        Assert.DoesNotContain(wb.Log.Items, item => item.Contains("[XYR/机制] Tick 2 | 探针", StringComparison.Ordinal));
        wb.StopSimulation();
    }
}