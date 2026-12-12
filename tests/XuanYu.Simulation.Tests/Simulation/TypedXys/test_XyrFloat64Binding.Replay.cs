using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XyrFloat64Binding
{
    [Fact]
    public void DynamicBindingPreservesModesBreakpointsAndReplay()
    {
        var expected = Run(0);
        Assert.Equal(expected, Run(1));
        Assert.Equal(expected, Run(2));
        Assert.Equal(expected, Run(3));
    }

    private static (long Value, ulong Random)[] Run(int mode)
    {
        var (world, id, binding, _) = Setup();
        var output = new XyrWorkflowStep("output", new Dictionary<string,string>
            { ["name"] = "delta", ["value"] = "input+1" });
        var interpreter = XyrWorkflowCompiler.Compile([output], XyrWorkflowRegistry.CreateDefault());
        var whole = XyrCompiledWorkflowCompiler.Compile([output]);
        var split = XyrCompiledWorkflowCompiler.CompilePartitioned([output]);
        var hits = new List<Guid>();
        var trace = new XyrWorkflowTrace(new XyrWorkflowDebugger([output.Id], (_, entry) =>
        {
            hits.Add(entry.StepId);
            return XyrWorkflowDebugCommand.Continue;
        }));
        Func<XyrMechanismContext, XyrMechanismResult> run = mode switch
        {
            0 => interpreter.Execute, 1 => whole.Execute, 2 => split.Execute,
            _ => ctx => split.ExecuteTraced(ctx, trace)
        };
        var session = new SimulationSession(world);
        var values = new List<(long, ulong)>();
        var definition = new XyrMechanismDefinition("动态回放", new Dictionary<string, XylValue>
            { ["input"] = XylValue.FromNumber(0.5) });
        session.RegisterMechanism(definition, 1, 0, ctx =>
        {
            Assert.Same(definition, ctx.Definition);
            var result = run(ctx);
            ulong draw = ctx.Random.NextUInt64();
            double delta = result.Outputs["delta"].AsNumber() + (double)(draw & 7) / 16d;
            ctx.WriteValue(id, binding, XylValue.FromNumber(ctx.ReadValue(id, binding).AsNumber() + delta));
            values.Add((BitConverter.DoubleToInt64Bits(ctx.ReadValue(id, binding).AsNumber()), draw));
            return result;
        });
        session.Start(42);
        session.EnableHistory(8);
        for (int i = 0; i < 6; i++) session.Step();
        var initial = values.ToArray();
        session.SetPaused(true);
        Assert.True(session.TryRestoreHistory(2));
        session.SetPaused(false);
        values.Clear();
        for (int i = 0; i < 4; i++) session.Step();
        Assert.Equal(initial[2..], values);
        Assert.Equal(10d, binding.Read(world, id).AsNumber());
        Assert.Equal(mode == 3 ? 10 : 0, hits.Count);
        return initial;
    }
}
