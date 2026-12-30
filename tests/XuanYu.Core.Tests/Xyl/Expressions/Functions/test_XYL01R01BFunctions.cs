using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R01BFunctions
{
    [Theory]
    [InlineData("abs(-4)", 4)]
    [InlineData("min(3, -2)", -2)]
    [InlineData("max(3, -2)", 3)]
    [InlineData("clamp(12, 0, 10)", 10)]
    [InlineData("clamp(-2, 0, 10)", 0)]
    [InlineData("clamp(4, 0, 10)", 4)]
    [InlineData("clamp(4, 2, 2)", 2)]
    [InlineData("floor(-1.2)", -2)]
    [InlineData("ceil(-1.2)", -1)]
    [InlineData("round(2.5)", 2)]
    [InlineData("round(3.5)", 4)]
    [InlineData("round(-2.5)", -2)]
    [InlineData("pow(2, 3)", 8)]
    [InlineData("sqrt(81)", 9)]
    [InlineData("exp(0)", 1)]
    [InlineData("ln(e)", 1)]
    [InlineData("log10(1000)", 3)]
    [InlineData("sin(pi / 2)", 1)]
    [InlineData("cos(pi)", -1)]
    [InlineData("tan(pi / 4)", 1)]
    [InlineData("asin(1)", Math.PI / 2)]
    [InlineData("acos(-1)", Math.PI)]
    [InlineData("atan(1)", Math.PI / 4)]
    [InlineData("atan2(1, -1)", 3 * Math.PI / 4)]
    [InlineData("degrees(pi)", 180)]
    [InlineData("radians(90)", Math.PI / 2)]
    [InlineData("lerp(10, 20, 0)", 10)]
    [InlineData("lerp(10, 20, 1)", 20)]
    [InlineData("lerp(10, 20, 0.25)", 12.5)]
    [InlineData("lerp(10, 20, 1.5)", 25)]
    [InlineData("max(abs(-3), sqrt(16)) + 2^3", 12)]
    [InlineData("sin(radians(30))", 0.5)]
    [InlineData("sign(-5)", -1)]
    [InlineData("trunc(-2.8)", -2)]
    [InlineData("frac(-2.75)", 0.25)]
    [InlineData("mod(-7, 3)", 2)]
    [InlineData("log2(8)", 3)]
    [InlineData("log(81, 3)", 4)]
    [InlineData("cbrt(-27)", -3)]
    [InlineData("sinh(0)", 0)]
    [InlineData("cosh(0)", 1)]
    [InlineData("tanh(0)", 0)]
    [InlineData("inverseLerp(10, 20, 25)", 1.5)]
    [InlineData("saturate(2)", 1)]
    [InlineData("smoothstep(0.25)", 0.15625)]
    [InlineData("smootherstep(0.25)", 0.103515625)]
    [InlineData("repeat(-1, 4)", 3)]
    [InlineData("pingpong(5, 3)", 1)]
    [InlineData("wrap(-1, 0, 4)", 3)]
    [InlineData("sigmoid(0)", 0.5)]
    [InlineData("step(2, 2)", 1)]
    public void NumericFunction(string source, double expected)
    {
        Assert.Equal(expected, XylExpression.Parse(source).Evaluate().AsNumber(), 12);
    }
}