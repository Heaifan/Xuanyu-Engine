using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using XuanYu.World;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed class test_XyrOutputCapacity
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FixedBranchKeysKeepRuntimeOrderPrecisionAndHistory(bool split)
    {
        XyrWorkflowStep[] steps =
        [
            Branch([Output("A", "input+0.25"), Output("a", "false"), Output("A", "-0")],
                [Output("a", "true"), Output("A", "input/3")]),
        ];
        var compiled = Compile(steps, split);
        var first = compiled.Execute(Context(7));
        var second = compiled.Execute(Context(-2));
        Assert.Equal(new[] { "A", "a" }, first.Outputs.Keys);
        Assert.Equal(new[] { "a", "A" }, second.Outputs.Keys);
        Assert.Equal(long.MinValue, BitConverter.DoubleToInt64Bits(first.Outputs["A"].AsNumber()));
        Assert.False(first.Outputs["a"].AsBoolean());
        Assert.True(second.Outputs["a"].AsBoolean());
        Assert.Equal(BitConverter.DoubleToInt64Bits(-2d / 3),
            BitConverter.DoubleToInt64Bits(second.Outputs["A"].AsNumber()));
        var dictionary = Assert.IsAssignableFrom<IDictionary<string, XylValue>>(first.Outputs);
        Assert.Throws<NotSupportedException>(() => dictionary["A"] = XylValue.FromNumber(100));
        Assert.Equal(first.Outputs.ToArray(),
            compiled.ExecuteTraced(Context(7), new XyrWorkflowTrace()).Outputs.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VariableBranchKeysKeepSparseAndDenseOutputsIndependent(bool split)
    {
        var optional = Enumerable.Range(1, 100).Select(i => Output($"optional{i}", "10/input")).ToArray();
        XyrWorkflowStep[] steps = [Output("base", "input"), Branch(optional, [])];
        var compiled = Compile(steps, split);
        var sparse = compiled.Execute(Context(0));
        var dense = compiled.Execute(Context(2));
        Assert.Equal(new[] { "base" }, sparse.Outputs.Keys);
        Assert.Equal(new[] { "base" }.Concat(Enumerable.Range(1, 100).Select(i => $"optional{i}")),
            dense.Outputs.Keys);
        Assert.Equal(5d, dense.Outputs["optional100"].AsNumber());
        Assert.Equal(0d, sparse.Outputs["base"].AsNumber());
        Assert.Equal(sparse.Outputs.ToArray(),
            compiled.ExecuteTraced(Context(0), new XyrWorkflowTrace()).Outputs.ToArray());
    }

    [Fact]
    public void PublicResultStillCopiesCallerOwnedDictionary()
    {
        var original = new Dictionary<string, XylValue> { ["A"] = XylValue.FromNumber(5) };
        var result = new XyrMechanismResult(original);
        original["A"] = XylValue.FromNumber(6);
        Assert.Equal(5d, result.Outputs["A"].AsNumber());
        Assert.False(result.Outputs.ContainsKey("a"));
    }

    private static XyrCompiledWorkflowProgram Compile(XyrWorkflowStep[] steps, bool split) =>
        split ? XyrCompiledWorkflowCompiler.CompilePartitioned(steps) :
            XyrCompiledWorkflowCompiler.Compile(steps);

    private static XyrWorkflowStep Output(string name, string source) =>
        new("output", new Dictionary<string, string> { ["name"] = name, ["value"] = source });

    private static XyrWorkflowStep Branch(XyrWorkflowStep[] then, XyrWorkflowStep[] otherwise) =>
        new("if", new Dictionary<string, string> { ["condition"] = "input>0" }, then, otherwise);

    private static XyrMechanismContext Context(double input)
    {
        var definition = new XyrMechanismDefinition("XYR输出容量", new Dictionary<string, XylValue>
        {
            ["input"] = XylValue.FromNumber(input)
        });
        var bus = new XyrEventBus();
        return new(definition, new WorldScene(), 1, 30, 1,
            new XyrRandomService(42).GetStream("capacity"), bus, new XyrEventQueue(bus));
    }
}
