using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R01(ITestOutputHelper output)
{
    [Fact]
    public void LayoutPreservesOrderAndCase()
    {
        var layout = new XyrVariableSlotLayout(["input", "x", "X", "x"]);
        Assert.Equal(3, layout.Count);
        Assert.Equal(0, layout.IndexOf("input"));
        Assert.Equal(1, layout.IndexOf("x"));
        Assert.Equal(2, layout.IndexOf("X"));
        Assert.Throws<KeyNotFoundException>(() => layout.IndexOf("INPUT"));
    }

    [Fact]
    public void MissingVariableMatchesRealEvaluator()
    {
        var layout = new XyrVariableSlotLayout(["x", "missing"]);
        var inputs = new Dictionary<string, XylValue>
        {
            ["x"] = XylValue.FromNumber(0)
        };
        var slots = layout.Bind(inputs);
        var expected = Assert.Throws<XylException>(() => XylExpression.Parse("x+missing").Evaluate(inputs));
        var actual = Assert.Throws<XylException>(() => slots.Read(layout.IndexOf("missing"), 2));
        Assert.Equal(expected.Message, actual.Message);
        Assert.Equal(expected.Position, actual.Position);
        Assert.Equal(0d, slots.Read(layout.IndexOf("x"), 0).AsNumber());
    }

    [Fact]
    public void WritesPreserveInputAndFrameIsolation()
    {
        var layout = new XyrVariableSlotLayout(["input", "flag", "branch"]);
        var inputs = new Dictionary<string, XylValue>
        {
            ["input"] = XylValue.FromNumber(8),
            ["flag"] = XylValue.FromBoolean(false),
            ["extra"] = XylValue.FromNumber(5)
        };
        var first = layout.Bind(inputs);
        var second = layout.Bind(inputs);
        int input = layout.IndexOf("input"), flag = layout.IndexOf("flag");
        int branch = layout.IndexOf("branch");
        first.Write(input, XylValue.FromNumber(9));
        first.Write(flag, XylValue.FromBoolean(true));
        first.Write(branch, XylValue.FromNumber(0));
        Assert.Equal(9d, first.Read(input, 0).AsNumber());
        Assert.True(first.Read(flag, 0).AsBoolean());
        Assert.Equal(0d, first.Read(branch, 0).AsNumber());
        Assert.Equal(8d, second.Read(input, 0).AsNumber());
        Assert.False(second.Read(flag, 0).AsBoolean());
        Assert.Throws<XylException>(() => second.Read(branch, 0));
        Assert.Equal(8d, inputs["input"].AsNumber());
        Assert.False(inputs["flag"].AsBoolean());
    }

    [Fact]
    public void MissingInputIsNotZeroAndCanBeAssignedLater()
    {
        var layout = new XyrVariableSlotLayout(["input"]);
        var slots = layout.Bind(new Dictionary<string, XylValue>());
        Assert.Throws<XylException>(() => slots.Read(0, 0));
        slots.Write(0, XylValue.FromBoolean(false));
        Assert.False(slots.Read(0, 0).AsBoolean());
        slots.Write(0, XylValue.FromNumber(0));
        Assert.Equal(0d, slots.Read(0, 0).AsNumber());
    }
}