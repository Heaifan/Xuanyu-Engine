using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR02R01C03B02C02Runtime
{
    [Fact]
    public void SteppingDoesNotReplayNativeEffectsOrConsumeExtraRandomValues()
    {
        int calls = 0;
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(new("sample", "随机采样", "测试扩展", [], false,
            (frame, _) => { calls++; frame.SetVariable("x", XylValue.FromNumber(frame.Context.Random.NextDouble())); }));
        var sample = new XyrWorkflowStep("sample", new Dictionary<string, string>());
        var output = new XyrWorkflowStep("output", new Dictionary<string, string> { ["name"] = "result", ["value"] = "x" });
        var program = XyrWorkflowCompiler.Compile([sample, output], registry);
        double plain = Run(program.Execute); Assert.Equal(1, calls);
        calls = 0;
        var observed = new List<int>();
        var trace = new XyrWorkflowTrace(new XyrWorkflowDebugger([], (_, _) =>
        { observed.Add(calls); return XyrWorkflowDebugCommand.Step; }));
        Assert.Equal(plain, Run(context => program.ExecuteTraced(context, trace)));
        Assert.Equal(new[] { 0, 1 }, observed); Assert.Equal(1, calls);
    }

    private static double Run(Func<XyrMechanismContext, XyrMechanismResult> execute)
    {
        var session = new SimulationSession(new WorldScene()); double result = 0;
        session.MechanismExecuted += e => result = e.Result.Outputs["result"].AsNumber();
        session.RegisterMechanism(new XyrMechanismDefinition("调试测试"), 1, 0, execute);
        session.Start(42);
        try { session.Step(); return result; }
        finally { session.Stop(); }
    }
}