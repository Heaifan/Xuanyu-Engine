using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R01BErrors
{
    [Theory]
    [InlineData("1 = 2", 2)]
    [InlineData("true & false", 5)]
    [InlineData("true | false", 5)]
    [InlineData("min(1,)", 6)]
    [InlineData("min(,1)", 4)]
    [InlineData("max(1 2)", 6)]
    [InlineData("abs(1", 5)]
    [InlineData("true &&", 7)]
    public void ParseError(string source, int position)
    {
        Assert.Equal(position, Assert.Throws<XylException>(() => XylExpression.Parse(source)).Position);
    }

    [Theory]
    [InlineData("true < false", 5)]
    [InlineData("1 == true", 2)]
    [InlineData("true != 1", 5)]
    [InlineData("!1", 0)]
    [InlineData("1 && true", 2)]
    [InlineData("true && 1", 5)]
    [InlineData("false || 1", 6)]
    [InlineData("true && missing", 8)]
    [InlineData("false || missing", 9)]
    [InlineData("if(1, 2, 3)", 0)]
    [InlineData("if(true, missing, 0)", 9)]
    [InlineData("if(false, 0, missing)", 13)]
    [InlineData("if(true, 1)", 0)]
    [InlineData("abs()", 0)]
    [InlineData("abs(1, 2)", 0)]
    [InlineData("abs(true)", 0)]
    [InlineData("min(1, false)", 0)]
    [InlineData("lerp(1, 2, false)", 0)]
    [InlineData("unknown(1)", 0)]
    [InlineData("ABS(1)", 0)]
    [InlineData("2 + sqrt(-1)", 4)]
    [InlineData("ln(0)", 0)]
    [InlineData("log10(-1)", 0)]
    [InlineData("asin(2)", 0)]
    [InlineData("acos(-2)", 0)]
    [InlineData("exp(1000)", 0)]
    [InlineData("pow(-2, 0.5)", 0)]
    [InlineData("clamp(2, 3, 1)", 0)]
    [InlineData("mod(1, 0)", 0)]
    [InlineData("mod(1, -2)", 0)]
    [InlineData("log(2, 1)", 0)]
    [InlineData("log(-1, 2)", 0)]
    [InlineData("log2(0)", 0)]
    [InlineData("sinh(1000)", 0)]
    [InlineData("sign(true)", 0)]
    [InlineData("inverseLerp(2, 2, 1)", 0)]
    [InlineData("repeat(1, 0)", 0)]
    [InlineData("pingpong(1, -1)", 0)]
    [InlineData("wrap(1, 2, 2)", 0)]
    public void EvaluationError(string source, int position)
    {
        XylExpression expression = XylExpression.Parse(source);
        Assert.Equal(position, Assert.Throws<XylException>(() => expression.Evaluate()).Position);
    }
}