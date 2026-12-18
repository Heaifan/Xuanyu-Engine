using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYR02R01C01Execution
{
    [Theory]
    [InlineData(8, 6)]
    [InlineData(2, 12)]
    [InlineData(12, 7)]
    public void Workflow_ExecutesNestedBranchesOnExistingScheduler(double input, double expected)
    {
        var definition = new XyrMechanismDefinition("工作流", new Dictionary<string, XylValue>
            { ["x"] = XylValue.FromNumber(input) });
        var steps = new XyrWorkflowStep[]
        {
            Step("set", "x", "x+1"),
            new("if", new Dictionary<string, string> { ["condition"] = "x>5" },
                [new("if", new Dictionary<string, string> { ["condition"] = "x>10" },
                    [Step("set", "x", "x-6")], [Step("set", "x", "x-3")])],
                [Step("set", "x", "x*4")]),
            Step("output", "result", "x")
        };
        var program = XyrWorkflowCompiler.Compile(steps, XyrWorkflowRegistry.CreateDefault());
        var session = new SimulationSession(new WorldScene(), 10);
        var results = new List<XyrMechanismExecution>();
        session.MechanismExecuted += results.Add;
        session.RegisterMechanism(definition, 2, 0, program.Execute);
        session.Start(42); session.Step();
        Assert.Empty(results);
        session.Step(); session.Step(); session.Step();
        Assert.Equal(new long[] { 2, 4 }, results.Select(r => r.Tick));
        Assert.All(results, r =>
        {
            Assert.Equal(definition.Id, r.MechanismId);
            Assert.Equal(expected, r.Result.Outputs["result"].AsNumber());
            Assert.Single(r.Result.Outputs);
        });
        Assert.Equal(input, definition.Inputs["x"].AsNumber());
        session.Stop();
        session.Start(42); session.Step(); session.Step();
        Assert.Equal(expected, results[^1].Result.Outputs["result"].AsNumber());
    }

    [Fact]
    public void RegisteredInstruction_ExecutesThroughSameProgram()
    {
        var registry = XyrWorkflowRegistry.CreateDefault();
        int originalCount = registry.Instructions.Count;
        registry.Register(new("twice", "双倍", "测试扩展",
            [new("value", "数值", XyrWorkflowParameterKind.Expression)], false,
            (frame, args) => frame.SetVariable("x", XylValue.FromNumber(
                args.Evaluate("value", frame).AsNumber() * 2))));
        var program = XyrWorkflowCompiler.Compile(
            [new("twice", new Dictionary<string, string> { ["value"] = "3+2" }),
             Step("output", "result", "x")], registry);
        var session = new SimulationSession(new WorldScene());
        var results = new List<XyrMechanismExecution>();
        session.MechanismExecuted += results.Add;
        session.RegisterMechanism(new XyrMechanismDefinition("扩展"), 1, 0, program.Execute);
        session.Start(42); session.Step();
        Assert.Equal(10d, Assert.Single(results).Result.Outputs["result"].AsNumber());
        Assert.Equal(originalCount + 1, registry.Instructions.Count);
        Assert.Equal("twice", registry.Get("twice").Id);
    }

    private static XyrWorkflowStep Step(string type, string name, string value) =>
        new(type, new Dictionary<string, string> { ["name"] = name, ["value"] = value });
}