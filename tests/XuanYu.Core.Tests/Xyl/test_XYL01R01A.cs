using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R01A
{
    [Theory]
    [InlineData("2 + 3 * 4", 14)]
    [InlineData("(2 + 3) * 4", 20)]
    [InlineData("10 - 3 - 2", 5)]
    [InlineData("20 / 5 / 2", 2)]
    [InlineData("17 % 5", 2)]
    [InlineData("-17 % 5", -2)]
    [InlineData("2^3^2", 512)]
    [InlineData("-2^2", -4)]
    [InlineData("(-2)^2", 4)]
    [InlineData("2^-2", 0.25)]
    [InlineData("2^-2^2", 0.0625)]
    [InlineData("+2 * --3", 6)]
    [InlineData(".5 + 1.", 1.5)]
    [InlineData("1.25e2 + 2E-1", 125.2)]
    [InlineData("1e+2", 100)]
    [InlineData("  2\n +\t3  ", 5)]
    [InlineData("pi + π", 2 * Math.PI)]
    [InlineData("e", Math.E)]
    [InlineData("0^0", 1)]
    public void NumericExpression(string source, double expected)
    {
        Assert.Equal(expected, XylExpression.Parse(source).Evaluate().AsNumber(), 12);
    }

    [Theory]
    [InlineData("true", true)]
    [InlineData("(false)", false)]
    public void BooleanLiteral(string source, bool expected)
    {
        XylValue result = XylExpression.Parse(source).Evaluate();
        Assert.True(result.IsBoolean);
        Assert.Equal(expected, result.AsBoolean());
    }

    [Fact]
    public void ParsedExpressionCanBeReused()
    {
        XylExpression expression = XylExpression.Parse("基础值 * 效率 + _补偿2");
        var variables = new Dictionary<string, XylValue>(StringComparer.Ordinal)
        {
            ["基础值"] = XylValue.FromNumber(10),
            ["效率"] = XylValue.FromNumber(2),
            ["_补偿2"] = XylValue.FromNumber(3)
        };
        Assert.Equal(23d, expression.Evaluate(variables).AsNumber());
        variables["基础值"] = XylValue.FromNumber(20);
        Assert.Equal(43d, expression.Evaluate(variables).AsNumber());
        variables["基础值"] = XylValue.FromNumber(10);
        Assert.Equal(23d, expression.Evaluate(variables).AsNumber());
    }

    [Fact]
    public void BooleanVariableRemainsBoolean()
    {
        var variables = new Dictionary<string, XylValue>(StringComparer.Ordinal)
        {
            ["启用"] = XylValue.FromBoolean(true)
        };
        Assert.True(XylExpression.Parse("启用").Evaluate(variables).AsBoolean());
    }

    [Fact]
    public void VariableNamesAreCaseSensitiveWithOrdinalBindings()
    {
        var variables = new Dictionary<string, XylValue>(StringComparer.Ordinal)
        {
            ["x"] = XylValue.FromNumber(2),
            ["X"] = XylValue.FromNumber(3)
        };
        Assert.Equal(5d, XylExpression.Parse("x + X").Evaluate(variables).AsNumber());
    }
}