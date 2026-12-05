using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R01AErrors
{
    [Theory]
    [InlineData("", 0)]
    [InlineData("1 +", 3)]
    [InlineData("(1 + 2", 6)]
    [InlineData("1 2", 2)]
    [InlineData("1 @ 2", 2)]
    [InlineData(".", 0)]
    [InlineData("1e+", 3)]
    [InlineData("1e309", 0)]
    [InlineData("2(3)", 1)]
    [InlineData("1..2", 2)]
    public void ParseErrorHasSourcePosition(string source, int position)
    {
        XylException error = Assert.Throws<XylException>(() => XylExpression.Parse(source));
        Assert.Equal(position, error.Position);
    }

    [Theory]
    [InlineData("1 / 0", 2)]
    [InlineData("1 % 0", 2)]
    [InlineData("(-1)^0.5", 4)]
    [InlineData("1e308 * 10", 6)]
    [InlineData("0^-1", 1)]
    [InlineData("2 + missing", 4)]
    [InlineData("true + 2", 5)]
    [InlineData("-false", 0)]
    public void EvaluationErrorHasSourcePosition(string source, int position)
    {
        XylExpression expression = XylExpression.Parse(source);
        XylException error = Assert.Throws<XylException>(() => expression.Evaluate());
        Assert.Equal(position, error.Position);
    }

    [Fact]
    public void ExternalNonFiniteValueIsRejected()
    {
        XylException error = Assert.Throws<XylException>(() => XylValue.FromNumber(double.NaN));
        Assert.Equal(-1, error.Position);
        Assert.Throws<XylException>(() => XylValue.FromNumber(double.PositiveInfinity));
        Assert.Throws<XylException>(() => XylValue.FromNumber(double.NegativeInfinity));
    }

    [Fact]
    public void ValueTypesCannotBeImplicitlyConverted()
    {
        Assert.Throws<XylException>(() => XylValue.FromBoolean(true).AsNumber());
        Assert.Throws<XylException>(() => XylValue.FromNumber(1).AsBoolean());
    }
}