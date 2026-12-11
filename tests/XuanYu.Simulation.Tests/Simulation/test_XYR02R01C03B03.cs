using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B03(ITestOutputHelper output)
{
    [Theory]
    [InlineData(8, 16, "THEN")]
    [InlineData(2, 3, "ELSE")]
    public void NativeAndWorkflowProduceEquivalentResults(double input, double expected, string branch)
    {
        var context = Context(input);
        var program = CreateProgram();
        var trace = new XyrWorkflowTrace();
        AssertResult(expected, Native(context));
        AssertResult(expected, program.Execute(context));
        AssertResult(expected, program.ExecuteTraced(context, trace));
        Assert.Equal(3, trace.Entries.Count);
        Assert.Equal(branch, Assert.Single(trace.Entries[1].Branches));
        Assert.All(trace.Entries, entry => Assert.Equal(XyrWorkflowTraceStatus.Completed, entry.Status));
        Assert.Equal(expected, trace.Entries[2].OutputsAfter["result"].AsNumber());
    }

    private static XyrMechanismContext Context(double input)
    {
        var definition = new XyrMechanismDefinition("性能对照", new Dictionary<string, XylValue>
            { ["input"] = XylValue.FromNumber(input) });
        var bus = new XyrEventBus();
        return new(definition, new WorldScene(), 1, 30, 1,
            new XyrRandomService(42).GetStream("benchmark"), bus, new XyrEventQueue(bus));
    }

    private static XyrWorkflowProgram CreateProgram()
    {
        return XyrWorkflowCompiler.Compile([
            Step("set", "x", "input"),
            new XyrWorkflowStep("if", new Dictionary<string, string> { ["condition"] = "x>5" },
                [Step("output", "result", "x*2")], [Step("output", "result", "x+1")])
        ], XyrWorkflowRegistry.CreateDefault());
    }

    private static XyrWorkflowStep Step(string type, string name, string value) =>
        new(type, new Dictionary<string, string> { ["name"] = name, ["value"] = value });

    private static XyrMechanismResult Native(XyrMechanismContext context)
    {
        double x = context.Inputs["input"].AsNumber();
        double result = x > 5 ? x * 2 : x + 1;
        return new(new Dictionary<string, XylValue>(StringComparer.Ordinal)
            { ["result"] = XylValue.FromNumber(result) });
    }
}