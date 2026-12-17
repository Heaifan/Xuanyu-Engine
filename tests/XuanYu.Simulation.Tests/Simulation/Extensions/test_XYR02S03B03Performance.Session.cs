using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02S03B03Performance
{
    [Fact]
    [Trait("Category", "XYRPerformance")]
    public void MixedSessionComparison()
    {
        var g = CreateGrowth();
        var sessions = new[] { new SimulationSession(g.World), new SimulationSession(g.World), new SimulationSession(g.World) };
        var definition = new XyrMechanismDefinition("B03-C");
        sessions[0].RegisterMechanism(definition, 1, 0, XyrWorkflowCompiler.Compile(g.Steps, g.Registry).Execute);
        Assert.Equal(XyrWorkflowExecutionMode.Compiled, sessions[1].RegisterWorkflow(definition, 1, 0, g.Steps, g.Registry));
        Assert.Null(sessions[1].LastWorkflowFallbackReason);
        sessions[2].RegisterMechanism(definition, 1, 0, g.Native);
        try
        {
            foreach (var session in sessions) session.Start(42);
            Compare("真实会话含调度", [SessionMode("A-解释", sessions[0], g), SessionMode("B-分段", sessions[1], g),
                SessionMode("C-原生同模型", sessions[2], g)], 32, 1024, GrowthSum, GrowthFinal);
            Assert.Equal(10d, Amount(g.World, g.Entity));
        }
        finally { foreach (var session in sessions) session.Stop(); }
    }

    private static Mode SessionMode(string name, SimulationSession session, Growth g)
    {
        double last = 0;
        session.MechanismExecuted += execution => last = execution.Result.Outputs["result"].AsNumber();
        return new(name, () => { session.Step(); return last; },
            () => Reset(session.RunningWorld!, g.Entity), () => Amount(session.RunningWorld!, g.Entity));
    }

    [Fact]
    public void MixedSessionReplayMatchesOriginalSequence()
    {
        var g = CreateGrowth(); var session = new SimulationSession(g.World);
        var observed = new List<double>();
        session.MechanismExecuted += execution => observed.Add(execution.Result.Outputs["result"].AsNumber());
        Assert.Equal(XyrWorkflowExecutionMode.Compiled,
            session.RegisterWorkflow(new("B03-C回放"), 1, 0, g.Steps, g.Registry));
        session.Start(42);
        try
        {
            session.EnableHistory(16);
            for (int i = 0; i < 6; i++) session.Step();
            Assert.Equal(new[] { 13d, 16d, 19d, 22d, 25d, 28d }, observed);
            Assert.Equal(28d, Amount(session.RunningWorld!, g.Entity));
            session.SetPaused(true); Assert.True(session.TryRestoreHistory(2));
            Assert.Equal(16d, Amount(session.RunningWorld!, g.Entity));
            observed.Clear(); session.SetPaused(false);
            for (int i = 0; i < 4; i++) session.Step();
            Assert.Equal(new[] { 19d, 22d, 25d, 28d }, observed);
            Assert.Equal(28d, Amount(session.RunningWorld!, g.Entity));
            Assert.Equal(10d, Amount(g.World, g.Entity));
        }
        finally { session.Stop(); }
    }
}