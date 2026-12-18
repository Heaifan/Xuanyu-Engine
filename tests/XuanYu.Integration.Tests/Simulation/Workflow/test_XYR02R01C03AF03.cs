using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyr;
using Xunit;

namespace XuanYu.Integration.Tests;

public sealed class test_XYR02R01C03AF03
{
    [Theory]
    [InlineData("x > 10", "x", ">", "10")]
    [InlineData("x + 1 <= (y * 2)", "x + 1", "<=", "y * 2")]
    [InlineData("(x > 0) == true", "x > 0", "==", "true")]
    public void SingleComparisonCanRoundTrip(string source, string l, string relation, string r)
    {
        Assert.True(XyrConditionText.TrySplit(source, out var left, out var op, out var right));
        Assert.Equal(l, left); Assert.Equal(relation, op); Assert.Equal(r, right);
        var values = new Dictionary<string, XylValue> { ["x"] = XylValue.FromNumber(12), ["y"] = XylValue.FromNumber(3) };
        Assert.Equal(XylExpression.Parse(source).Evaluate(values).AsBoolean(),
            XylExpression.Parse(XyrConditionText.Compose(left, op, right)).Evaluate(values).AsBoolean());
    }

    [Theory]
    [InlineData("true")]
    [InlineData("x > 10 && y > 0")]
    [InlineData("x < y || y == 1")]
    [InlineData("x > y > 0")]
    [InlineData("(x > 10)")]
    public void ComplexOrNonComparisonStaysFree(string source) => Assert.False(XyrConditionText.TrySplit(source, out _, out _, out _));

    [Fact]
    public void VisualOperandsPreservePrecedence()
    {
        string result = XyrConditionText.Compose("1 + 2", "==", "3 * 1");
        Assert.Equal("(1 + 2) == (3 * 1)", result);
        Assert.True(XylExpression.Parse(result).Evaluate().AsBoolean());
        Assert.Equal("x > 10", XyrConditionText.Compose("x", ">", "10"));
    }
}