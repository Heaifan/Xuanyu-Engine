using XuanYu.Editor.Pages;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B05EnabledMechanisms : IDisposable
{
    private readonly string _root = Path.Combine(Environment.CurrentDirectory, $"XYR-C01-{Guid.NewGuid():N}");

    [Fact]
    public void EnabledWorkflowPersistsAndRunsOnlyWhenEnabled()
    {
        var wb = new Workbench();
        wb.CreateProject(_root, "机制试验", r => r.AppendStarterResources(null));
        XyrWorkflowStep[] steps = [
            new(XyrPeriodicTrigger.InstructionId, new Dictionary<string, string>
                { ["periodTicks"] = "2", ["order"] = "0" }),
            new("output", new Dictionary<string, string> { ["name"] = "result", ["value"] = "75" })];
        string path = wb.Project.Resources!.CreateXyrWorkflow("周期机制", steps);
        Assert.False(wb.IsMechanismEnabled(path));
        wb.SetMechanismEnabled(path, true);
        wb.SetMechanismEnabled(path, true);
        Guid id = Assert.Single(wb.Project.Current!.Manifest.EnabledMechanismIds!);
        wb.CloseProject();
        wb.OpenProject(_root);
        Assert.True(wb.IsMechanismEnabled(path));
        var results = new List<XyrMechanismExecution>();
        wb.Simulation.MechanismExecuted += results.Add;
        for (int i = 0; i < 2; i++)
        {
            results.Clear();
            wb.StartSimulation();
            Assert.Throws<InvalidOperationException>(() => wb.SetMechanismEnabled(path, false));
            wb.Simulation.Step(); Assert.Empty(results);
            wb.Simulation.Step();
            var result = Assert.Single(results);
            Assert.Equal(id.ToString("D"), result.MechanismId);
            Assert.Equal(75d, result.Result.Outputs["result"].AsNumber());
            wb.StopSimulation();
        }
        wb.SetMechanismEnabled(path, false);
        wb.CloseProject(); wb.OpenProject(_root);
        Assert.False(wb.IsMechanismEnabled(path));
        results.Clear(); wb.StartSimulation();
        wb.Simulation.Step(); wb.Simulation.Step();
        Assert.Empty(results);
        wb.StopSimulation(); wb.CloseProject();
    }

    [Fact]
    public void EnabledEventWorkflowUsesRealRegistryAndClearsOnStop()
    {
        var wb = new Workbench();
        wb.CreateProject(_root, "事件试验", r => r.AppendStarterResources(null));
        var resources = wb.Project.Resources!;
        string receiver = resources.CreateXyrWorkflow("接收", [
            new("trigger.event", new Dictionary<string, string> { ["eventType"] = "delivery" }),
            new("time.now", new Dictionary<string, string> { ["name"] = "tick" }),
            new("output", new Dictionary<string, string> { ["name"] = "received", ["value"] = "tick" })]);
        string sender = resources.CreateXyrWorkflow("发送", [
            new("trigger.periodic", new Dictionary<string, string> { ["periodTicks"] = "1", ["order"] = "0" }),
            new("event.publish", new Dictionary<string, string>
                { ["eventType"] = "delivery", ["payload"] = "{}", ["source"] = "none" })]);
        wb.SetMechanismEnabled(receiver, true);
        wb.SetMechanismEnabled(sender, true);
        var outputs = new List<double>();
        wb.Simulation.MechanismExecuted += e =>
        {
            if (e.Result.Outputs.TryGetValue("received", out var result)) outputs.Add(result.AsNumber());
        };
        wb.CloseProject(); wb.OpenProject(_root);
        for (int i = 0; i < 2; i++)
        {
            outputs.Clear(); wb.StartSimulation(); wb.Simulation.Step(); wb.Simulation.Step();
            Assert.Equal(new[] { 1d, 2d }, outputs);
            wb.StopSimulation();
        }
        wb.SetMechanismEnabled(receiver, false);
        outputs.Clear(); wb.StartSimulation(); wb.Simulation.Step(); Assert.Empty(outputs);
        wb.StopSimulation(); wb.CloseProject();
    }

    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }
}