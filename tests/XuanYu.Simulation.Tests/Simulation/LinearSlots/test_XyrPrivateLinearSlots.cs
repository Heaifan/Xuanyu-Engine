using System.Reflection;
using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XyrPrivateLinearSlots
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneInputAndOneHundredPureNumericNamesNeedOnlyOneSlot(bool split)
    {
        XyrWorkflowStep[] steps = Chain(100, independent: true, input: true);
        var program = Compile(steps, split);
        Assert.Equal(new[] { "input" }, Names(program));
        var context = Context(("input", XylValue.FromNumber(7d)));
        Assert.Equal(BitConverter.DoubleToInt64Bits(307d),
            BitConverter.DoubleToInt64Bits(Parity(program, steps, context).Outputs["result"].AsNumber()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LiteralsAndPrivateLocalsNeedNoSlots(bool split)
    {
        XyrWorkflowStep[] steps = Chain(8, independent: true, input: false);
        var program = Compile(steps, split);
        Assert.Empty(Names(program));
        var context = Context(("v0", XylValue.FromBoolean(true))); // first assignment overwrites input
        Assert.Equal(BitConverter.DoubleToInt64Bits(24d),
            BitConverter.DoubleToInt64Bits(Parity(program, steps, context).Outputs["result"].AsNumber()));
    }

    private static XyrWorkflowStep[] Chain(int count, bool independent, bool input)
    {
        var steps = new List<XyrWorkflowStep>();
        string previous = "input";
        for (int i=0; i<count; i++)
        {
            string name = independent ? $"v{i}" : "temp";
            steps.Add(Step("set", name, i==0 && !input ? "3" : $"{previous}+3"));
            previous = name;
        }
        steps.Add(Step("output", "result", previous));
        return steps.ToArray();
    }

    private static XyrCompiledWorkflowProgram Compile(XyrWorkflowStep[] steps, bool split) =>
        split ? XyrCompiledWorkflowCompiler.CompilePartitioned(steps) : XyrCompiledWorkflowCompiler.Compile(steps);

    private static string[] Names(XyrCompiledWorkflowProgram program)
    {
        var layout = (XyrVariableSlotLayout)GetField(program, "_layout");
        return (string[])GetField(layout, "_names");
    }

    private static object GetField(object instance, string name) =>
        instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(instance)!;

    private static XyrMechanismContext Context(params (string Name, XylValue Value)[] inputs)
    {
        var definition = new XyrMechanismDefinition("C08-A", inputs.ToDictionary(x=>x.Name,x=>x.Value,StringComparer.Ordinal));
        var bus = new XyrEventBus();
        return new(definition, new WorldScene(), 1, 30, 1,
            new XyrRandomService(42).GetStream("C08"), bus, new XyrEventQueue(bus));
    }

    private static XyrWorkflowStep Step(string kind, string name, string value) =>
        new(kind, new Dictionary<string,string> { ["name"]=name, ["value"]=value });

    private static XyrWorkflowStep Branch(string condition, XyrWorkflowStep[] then, XyrWorkflowStep[] otherwise) =>
        new("if", new Dictionary<string,string> { ["condition"]=condition }, then, otherwise);
}
