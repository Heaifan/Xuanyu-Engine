using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XyrPrivateLinearSlots
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IndependentReductionKeepsOnlyInputsAndPreservesSnapshots(bool split)
    {
        var steps = test_XyrNumericOutputReduction.Independent();
        var compiled = Compile(steps, split);
        Assert.Equal(new[] { "input", "jitter" }, Names(compiled));

        var first = Parity(compiled, steps, test_XyrNumericOutputReduction.Context(8, 0.125));
        var original = first.Outputs["result"];
        var next = Parity(compiled, steps, test_XyrNumericOutputReduction.Context(-2, -0.125));
        Assert.NotEqual(original, next.Outputs["result"]);
        Assert.Equal(original, first.Outputs["result"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MixedOutputAndBooleanReassignmentDoNotLeakLocalValues(bool split)
    {
        XyrWorkflowStep[] steps =
        [
            Step("set", "a", "x+1"),
            Step("set", "b", "a*2"),
            Step("output", "sum", "(0+a+b)/2"),
            Step("output", "mixed", "a+X"),
            Step("set", "a", "a>0"),
            Step("output", "flag", "a"),
            Step("set", "a", "b-1"),
            Step("output", "last", "(a+b)/2")
        ];
        var compiled = Compile(steps, split);
        Assert.Equal(new[] { "x", "X", "a" }, Names(compiled));
        var result = Parity(compiled, steps, Context(("x", XylValue.FromNumber(3)),
            ("X", XylValue.FromNumber(10)), ("a", XylValue.FromBoolean(false))));
        Assert.Equal(6d, result.Outputs["sum"].AsNumber());
        Assert.Equal(14d, result.Outputs["mixed"].AsNumber());
        Assert.True(result.Outputs["flag"].AsBoolean());
        Assert.Equal(7.5d, result.Outputs["last"].AsNumber());
        ErrorParity(compiled, steps, Context(("x", XylValue.FromNumber(3))), "a+X");
    }
}
