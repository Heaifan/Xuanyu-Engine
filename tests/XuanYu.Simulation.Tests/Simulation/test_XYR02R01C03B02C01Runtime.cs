using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR02R01C03B02C01Runtime
{
    [Fact]
    public void NativeInstructionAndRandomStreamAreIdenticalWithTracing()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(new("sample", "随机采样", "测试扩展", [], false,
            (frame, _) => frame.SetVariable("sample", XylValue.FromNumber(frame.Context.Random.NextDouble()))));
        var sample = new XyrWorkflowStep("sample", new Dictionary<string, string>());
        var output = new XyrWorkflowStep("output", new Dictionary<string, string>
            { ["name"] = "result", ["value"] = "sample+x" });
        var program = XyrWorkflowCompiler.Compile([sample, output], registry);
        var trace = new XyrWorkflowTrace();
        var plain = Run(program.Execute);
        var observed = Run(context => program.ExecuteTraced(context, trace));
        Assert.Equal(plain, observed);
        Assert.Equal(new[] { 1L, 1L, 2L, 2L }, trace.Entries.Select(e => e.Tick));
        Assert.Equal(new[] { sample.Id, output.Id, sample.Id, output.Id }, trace.Entries.Select(e => e.StepId));
        Assert.Equal(5d, trace.Entries[0].VariablesBefore["x"].AsNumber());
        Assert.False(trace.Entries[2].VariablesBefore.ContainsKey("sample"));
        Assert.Equal(plain[0], trace.Entries[1].OutputsAfter["result"].AsNumber());
        Assert.Equal(plain[1], trace.Entries[3].OutputsAfter["result"].AsNumber());
    }

    private static double[] Run(Func<XyrMechanismContext, XyrMechanismResult> execute)
    {
        var definition = new XyrMechanismDefinition("随机机制", new Dictionary<string, XylValue>
            { ["x"] = XylValue.FromNumber(5) });
        var session = new SimulationSession(new WorldScene());
        var results = new List<double>();
        session.MechanismExecuted += e => results.Add(e.Result.Outputs["result"].AsNumber());
        session.RegisterMechanism(definition, 1, 0, execute);
        session.Start(42);
        try { session.Step(); session.Step(); }
        finally { session.Stop(); }
        return results.ToArray();
    }
}