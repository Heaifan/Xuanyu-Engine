using XuanYu.Editor.Pages;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYR02S03B05MechanismHistory : IDisposable
{
    private readonly string _root = Path.Combine(Environment.CurrentDirectory, $"XYR-H04-{Guid.NewGuid():N}");

    [Fact]
    public void RecordsFollowHistoryAndSessionLifetime()
    {
        var wb = new Workbench();
        wb.CreateProject(_root, "机制历史", r => r.AppendStarterResources(null));
        var resources = wb.Project.Resources!;
        string path = resources.CreateXyrWorkflow("周期机制", Steps());
        wb.SetMechanismEnabled(path, true);
        var session = wb.Simulation;
        try
        {
            wb.StartSimulation();
            session.SetPaused(true);
            for (int i = 0; i < 6; i++) session.Step();
            Assert.Equal(new long[] { 2, 4, 6 }, session.MechanismHistory.Select(e => e.Tick));
            Assert.All(session.MechanismHistory, e => Assert.Equal(75d, e.Result.Outputs["result"].AsNumber()));
            Assert.True(session.TryRestoreHistory(4));
            Assert.Equal(new long[] { 2, 4 }, session.MechanismHistory.Select(e => e.Tick));
            session.Step(); session.Step();
            Assert.Equal(new long[] { 2, 4, 6 }, session.MechanismHistory.Select(e => e.Tick));
            for (int i = 0; i < 602; i++) session.Step();
            Assert.All(session.MechanismHistory, e => Assert.True(e.Tick >= session.OldestHistoryTick!.Value));
            Assert.Equal(608L, session.MechanismHistory.Last().Tick);
            wb.StopSimulation();
            Assert.Empty(session.MechanismHistory);
            wb.StartSimulation();
            Assert.Empty(session.MechanismHistory);
            session.Step(); session.Step();
            Assert.Equal(2L, Assert.Single(session.MechanismHistory).Tick);
        }
        finally
        {
            if (wb.IsSimulating) wb.StopSimulation();
            wb.CloseProject();
        }
    }

    private static XyrWorkflowStep[] Steps() =>
    [
        new(XyrPeriodicTrigger.InstructionId, new Dictionary<string, string>
            { ["periodTicks"] = "2", ["order"] = "0" }),
        new("output", new Dictionary<string, string> { ["name"] = "result", ["value"] = "75" })
    ];

    public void Dispose() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }
}