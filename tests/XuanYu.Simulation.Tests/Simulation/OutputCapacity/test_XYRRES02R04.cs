using System.Reflection;
using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XYRRES02R04
{
    private const BindingFlags InternalInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConditionalFloorUsesOrdinalIntersectionWithoutChangingSnapshot(bool split)
    {
        XyrWorkflowStep[] steps = [
            Out("A", "input"), Branch([Out("shared", "-0"), Out("a", "input>0"), Out("A", "2")],
                [Out("a", "input>0"), Out("shared", "-0"), Out("optional", "3")]), Out("a", "input>0")
        ];
        var program = Compile(steps, split);
        var before = program.Execute(Context(1));
        var after = program.Execute(Context(-1));
        Assert.Equal(new[] { "A", "shared", "a" }, before.Outputs.Keys);
        Assert.Equal(new[] { "A", "a", "shared", "optional" }, after.Outputs.Keys);
        Assert.Equal(2d, before.Outputs["A"].AsNumber());
        Assert.True(before.Outputs["a"].AsBoolean());
        Assert.False(after.Outputs["a"].AsBoolean());
        Assert.Equal(long.MinValue, BitConverter.DoubleToInt64Bits(before.Outputs["shared"].AsNumber()));
        Assert.False(before.Outputs.ContainsKey("optional"));
        Assert.NotSame(before.Outputs, after.Outputs);
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, XylValue>)before.Outputs).Clear());
        Assert.Null(Field(program, "_outputCapacity"));
        Assert.Equal(3, Field(program, "_initialOutputCapacity"));
    }

    [Fact]
    public void FixedKeysRetainExactStrategyEvenWhenOrderDiffers()
    {
        var program = Compile([Branch([Out("A", "1"), Out("a", "2")], [Out("a", "3"), Out("A", "4")]),
            Out("A", "5")], false);
        Assert.Equal(new[] { "A", "a" }, program.Execute(Context(1)).Outputs.Keys);
        Assert.Equal(new[] { "a", "A" }, program.Execute(Context(-1)).Outputs.Keys);
        Assert.Equal(2, Field(program, "_outputCapacity"));
        Assert.Equal(2, Field(program, "_initialOutputCapacity"));
    }

    [Fact]
    public void NestedAsymmetricPathsKeepOnlyProvenKeys()
    {
        var program = Compile([Branch(
            [Out("common", "1"), Branch([Out("maybe", "2")], [])],
            [Out("common", "3"), Out("elseOnly", "4")]), Out("common", "5")], true);
        Assert.Null(Field(program, "_outputCapacity"));
        Assert.Equal(1, Field(program, "_initialOutputCapacity"));
        Assert.Equal(5d, program.Execute(Context(1)).Outputs["common"].AsNumber());
    }

    [Fact]
    public void UnknownEmitterDisablesBothProofs()
    {
        var type = typeof(XyrCompiledWorkflowCompiler).Assembly.GetType("XuanYu.Runtime.XyrWorkflowOutputCapacity")!;
        var determine = type.GetMethod("Determine", BindingFlags.Static | BindingFlags.NonPublic)!;
        XyrWorkflowStep[] steps = [Out("A", "1"), Branch([new("futureEmitter", new Dictionary<string, string>())], [])];
        Assert.Equal(((int?)null, 0), determine.Invoke(null, [steps]));
    }

    private static object? Field(XyrCompiledWorkflowProgram p, string name)
    {
        var field = typeof(XyrCompiledWorkflowProgram).GetField(name, InternalInstance);
        Assert.NotNull(field);
        return field.GetValue(p);
    }

    private static XyrCompiledWorkflowProgram Compile(XyrWorkflowStep[] steps, bool split) =>
        split ? XyrCompiledWorkflowCompiler.CompilePartitioned(steps) : XyrCompiledWorkflowCompiler.Compile(steps);

    private static XyrWorkflowStep Out(string name, string formula) =>
        new("output", new Dictionary<string, string> { ["name"] = name, ["value"] = formula });

    private static XyrWorkflowStep Branch(XyrWorkflowStep[] yes, XyrWorkflowStep[] no) =>
        new("if", new Dictionary<string, string> { ["condition"] = "input>0" }, yes, no);

    private static XyrMechanismContext Context(double input)
    {
        var bus = new XyrEventBus();
        return new(new XyrMechanismDefinition("test", new Dictionary<string, XylValue>
            { ["input"] = XylValue.FromNumber(input) }), new WorldScene(), 1, 30, 1,
            new XyrRandomService(42).GetStream("test"), bus, new XyrEventQueue(bus));
    }
}
