using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XyrLinearNumericReplay
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EligibleWorkflowPreservesTraceBreakpointsAndSeededHistoryReplay(bool native)
    {
        XyrWorkflowStep[] steps = [Step("set","x","input+3"), Step("set","x","x*x"), Step("output","y","x-1")];
        if (native) steps = [..steps[..2], Step("math.abs", "x", "-x"), steps[2]];
        var hits = new List<Guid>();
        var debugger = new XyrWorkflowDebugger([steps[^1].Id], (_, entry) =>
        {
            hits.Add(entry.StepId);
            return XyrWorkflowDebugCommand.Continue;
        });
        var trace = new XyrWorkflowTrace(debugger);
        var compiled = Sequence(steps, null, XyrWorkflowExecutionMode.Compiled);
        var traced = Sequence(steps, trace, XyrWorkflowExecutionMode.Traced);
        Assert.Equal(compiled.Output, traced.Output);
        Assert.Equal(compiled.Draws, traced.Draws);
        Assert.All(compiled.Output, x => Assert.Equal(BitConverter.DoubleToInt64Bits(24d), x.Bits));
        Assert.Equal(10, hits.Count(id => id == steps[^1].Id));
        Assert.Equal(steps.Length * 10, trace.Entries.Count);
    }

    private static ((long Tick,long Bits)[] Output, (long Tick,ulong Word)[] Draws) Sequence(
        XyrWorkflowStep[] steps, XyrWorkflowTrace? trace, XyrWorkflowExecutionMode mode)
    {
        var session = new SimulationSession(new WorldScene());
        var definition = new XyrMechanismDefinition("线性回放", new Dictionary<string, XylValue>
        { ["input"] = XylValue.FromNumber(2) });
        var output = new List<(long Tick,long Bits)>();
        var draws = new List<(long Tick,ulong Word)>();
        session.MechanismExecuted += result =>
            output.Add((result.Tick, BitConverter.DoubleToInt64Bits(result.Result.Outputs["y"].AsNumber())));
        session.RegisterMechanism("独立随机", 1, 0, context => draws.Add((context.Tick, context.Random.NextUInt64())));
        Assert.Equal(mode, session.RegisterWorkflow(definition, 1, 1, steps, XyrWorkflowRegistry.CreateDefault(), trace));

        session.Start(42);
        try
        {
            session.EnableHistory(12);
            for (int i = 0; i < 6; i++) session.Step();
            Assert.Equal(6, output.Count);
            Assert.Equal(6, draws.Count);
            var first = (output.ToArray(), draws.ToArray());
            session.SetPaused(true);
            Assert.True(session.TryRestoreHistory(2));
            output.Clear();
            draws.Clear();
            session.SetPaused(false);
            for (int i = 0; i < 4; i++) session.Step();
            Assert.Equal(first.Item1[2..], output.ToArray());
            Assert.Equal(first.Item2[2..], draws.ToArray());
            return first;
        }
        finally { session.Stop(); }
    }

    private static XyrWorkflowStep Step(string kind, string name, string value) =>
        new(kind, new Dictionary<string,string> { ["name"] = name, ["value"] = value });
}
