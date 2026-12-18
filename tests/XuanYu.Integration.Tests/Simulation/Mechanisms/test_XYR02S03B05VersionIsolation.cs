using XuanYu.Editor.Pages;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B05VersionIsolation : IDisposable
{
    private readonly string _root = Path.Combine(Environment.CurrentDirectory, $"XYR-H02-{Guid.NewGuid():N}");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SavedVersionAppliesOnlyAfterRestart(bool paused)
    {
        var wb = new Workbench();
        wb.CreateProject(_root, "版本隔离试验", r => r.AppendStarterResources(null));
        var resources = wb.Project.Resources!;
        string path = resources.CreateXyrWorkflow("周期机制", Steps("30", "75"));
        wb.SetMechanismEnabled(path, true);
        Guid id = Assert.Single(wb.Project.Current!.Manifest.EnabledMechanismIds!);
        var results = new List<XyrMechanismExecution>();
        wb.Simulation.MechanismExecuted += results.Add;
        try
        {
            wb.StartSimulation();
            Advance(wb, 30);
            AssertExecution(Assert.Single(results), id, 30, 75);
            wb.Simulation.SetPaused(paused);
            resources.UpdateXyrWorkflow(id, Steps("60", "125"));
            var saved = resources.OpenXyrWorkflow(path);
            Assert.Equal(id, saved.AssetId);
            wb.Simulation.SetPaused(true);
            Advance(wb, 30);
            Assert.Equal(2, results.Count);
            AssertExecution(results[1], id, 60, 75);
            Advance(wb, 30);
            Assert.Equal(3, results.Count);
            AssertExecution(results[2], id, 90, 75);
            wb.StopSimulation();
            results.Clear();
            wb.StartSimulation();
            Advance(wb, 59);
            Assert.Empty(results);
            Advance(wb, 1);
            AssertExecution(Assert.Single(results), id, 60, 125);
            Advance(wb, 60);
            Assert.Equal(2, results.Count);
            AssertExecution(results[1], id, 120, 125);
        }
        finally
        {
            if (wb.IsSimulating) wb.StopSimulation();
            wb.CloseProject();
        }
    }

    private static XyrWorkflowStep[] Steps(string period, string value) =>
    [
        new(XyrPeriodicTrigger.InstructionId, new Dictionary<string, string>
            { ["periodTicks"] = period, ["order"] = "0" }),
        new("output", new Dictionary<string, string> { ["name"] = "result", ["value"] = value })
    ];

    private static void Advance(Workbench wb, int count)
    {
        for (int i = 0; i < count; i++) wb.Simulation.Step();
    }

    private static void AssertExecution(XyrMechanismExecution result, Guid id, long tick, double value)
    {
        Assert.Equal(id.ToString("D"), result.MechanismId);
        Assert.Equal(tick, (long)result.Tick);
        Assert.Equal(value, result.Result.Outputs["result"].AsNumber());
    }

    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }
}