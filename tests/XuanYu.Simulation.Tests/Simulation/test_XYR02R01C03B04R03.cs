using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R03(ITestOutputHelper output)
{
    private static XyrMechanismContext Context(double input)
    {
        var definition = new XyrMechanismDefinition("整体机制对照", new Dictionary<string, XylValue>
        {
            ["input"] = XylValue.FromNumber(input)
        });
        var bus = new XyrEventBus();
        return new(definition, new WorldScene(), 1, 30, 1,
            new XyrRandomService(42).GetStream("benchmark"), bus, new XyrEventQueue(bus));
    }

    private static XyrWorkflowStep Step(string kind, string name, string value) =>
        new(kind, new Dictionary<string, string> { ["name"] = name, ["value"] = value });

    private static XyrWorkflowStep Branch(string condition, IReadOnlyList<XyrWorkflowStep> then,
        IReadOnlyList<XyrWorkflowStep>? otherwise = null) =>
        new("if", new Dictionary<string, string> { ["condition"] = condition }, then, otherwise);

    private static XyrWorkflowProgram Interpret(IReadOnlyList<XyrWorkflowStep> steps) =>
        XyrWorkflowCompiler.Compile(steps, XyrWorkflowRegistry.CreateDefault());

    private static void AssertSame(XyrMechanismResult expected, XyrMechanismResult actual)
    {
        Assert.Equal(expected.Outputs.Keys.ToArray(), actual.Outputs.Keys.ToArray());
        foreach (var (name, value) in expected.Outputs)
        {
            var other = actual.Outputs[name];
            Assert.Equal(value.IsBoolean, other.IsBoolean);
            if (value.IsBoolean) Assert.Equal(value.AsBoolean(), other.AsBoolean());
            else Assert.Equal(BitConverter.DoubleToInt64Bits(value.AsNumber()),
                BitConverter.DoubleToInt64Bits(other.AsNumber()));
        }
    }

    [Fact]
    public void EmptyAndRepeatedOutputsMatch()
    {
        var context = Context(8);
        AssertSame(Interpret([]).Execute(context), XyrCompiledWorkflowCompiler.Compile([]).Execute(context));
        XyrWorkflowStep[] steps = [Step("output", "a", "input"), Step("set", "input", "input+1"),
            Step("output", "b", "false"), Step("output", "a", "input"), Step("output", "c", "-0")];
        var program = XyrCompiledWorkflowCompiler.Compile(steps);
        AssertSame(Interpret(steps).Execute(context), program.Execute(context));
        AssertSame(Interpret(steps).Execute(Context(2)), program.Execute(Context(2)));
        Assert.Equal(8d, context.Inputs["input"].AsNumber());
    }

    [Theory]
    [InlineData("missing+1")]
    [InlineData("input/0")]
    [InlineData("true+missing")]
    [InlineData("sqrt(-1)")]
    public void ErrorsMatch(string source)
    {
        XyrWorkflowStep[] steps = [Step("output", "result", source)];
        var context = Context(8);
        var compiled = XyrCompiledWorkflowCompiler.Compile(steps);
        var expected = Assert.Throws<XylException>(() => Interpret(steps).Execute(context));
        var actual = Assert.Throws<XylException>(() => compiled.Execute(context));
        Assert.Equal(expected.Message, actual.Message);
        Assert.Equal(expected.Position, actual.Position);
    }
}