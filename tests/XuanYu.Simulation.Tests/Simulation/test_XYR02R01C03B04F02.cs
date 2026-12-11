using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR02R01C03B04F02
{
    [Fact]
    public void RegisteredCompiledAndTracedWorkflowsMatchAcrossTicks()
    {
        XyrWorkflowStep[] steps = [Step("set", "x", "input+1"), Step("output", "result", "x*2")];
        var registry = XyrWorkflowRegistry.CreateDefault();
        var trace = new XyrWorkflowTrace();
        var fast = Run(steps, registry, null, XyrWorkflowExecutionMode.Compiled);
        var traced = Run(steps, registry, trace, XyrWorkflowExecutionMode.Traced);
        Assert.NotEmpty(fast);
        Assert.Equal(fast.ToArray(), traced.ToArray());
        Assert.All(fast, item => Assert.Equal(18d, item.Value));
        Assert.Equal(fast.Count * 2, trace.Entries.Count);
    }

    [Fact]
    public void CustomRegistryWithBuiltinIdUsesItsOwnInstruction()
    {
        var registry = new XyrWorkflowRegistry();
        var output = XyrWorkflowRegistry.CreateDefault().Get("output");
        registry.Register(output with { Execute = (frame, args) =>
            frame.SetOutput(args.Name("name"), XylValue.FromNumber(99)) });
        var results = Run([Step("output", "result", "1")], registry, null, XyrWorkflowExecutionMode.Interpreted);
        Assert.NotEmpty(results);
        Assert.All(results, item => Assert.Equal(99d, item.Value));
    }

    [Fact]
    public void CustomInstructionInBranchKeepsInterpreter()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        registry.Register(new("native", "原生扩展", "测试", [], false,
            (frame, _) => frame.SetVariable("x", XylValue.FromNumber(17))));
        var branch = new XyrWorkflowStep("if", new Dictionary<string, string> { ["condition"] = "true" },
            [new XyrWorkflowStep("native", new Dictionary<string, string>())]);
        var results = Run([branch, Step("output", "result", "x")], registry, null, XyrWorkflowExecutionMode.Interpreted);
        Assert.NotEmpty(results);
        Assert.All(results, item => Assert.Equal(17d, item.Value));
    }

    private static XyrWorkflowStep Step(string id, string name, string value) =>
        new(id, new Dictionary<string, string> { ["name"] = name, ["value"] = value });

    private static List<(long Tick, double Value)> Run(IReadOnlyList<XyrWorkflowStep> steps,
        XyrWorkflowRegistry registry, XyrWorkflowTrace? trace, XyrWorkflowExecutionMode expected)
    {
        var session = new SimulationSession(new WorldScene());
        var definition = new XyrMechanismDefinition("接入验证", new Dictionary<string, XylValue>
        { ["input"] = XylValue.FromNumber(8) });
        var results = new List<(long Tick, double Value)>();
        session.MechanismExecuted += result => results.Add((result.Tick, result.Result.Outputs["result"].AsNumber()));
        Assert.Equal(expected, session.RegisterWorkflow(definition, 2, 0, steps, registry, trace));
        session.Start(42);
        try { for (int i = 0; i < 6; i++) session.Step(); }
        finally { session.Stop(); }
        Assert.Equal(8d, definition.Inputs["input"].AsNumber());
        return results;
    }
}