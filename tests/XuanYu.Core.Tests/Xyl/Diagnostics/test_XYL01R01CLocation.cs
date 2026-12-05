using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R01CLocation
{
    [Theory]
    [InlineData("1 +\n@", 2, 1)]
    [InlineData("1+\r\n", 2, 1)]
    [InlineData("1+\r", 2, 1)]
    [InlineData("1+\n  ", 2, 3)]
    [InlineData("基础 + @", 1, 6)]
    [InlineData("1+\r\n2+\r@", 3, 1)]
    public void ParseErrorLocation(string source, int line, int column)
    {
        var error = Assert.Throws<XylException>(() => XylExpression.Parse(source));
        Assert.Equal<XylSourceLocation?>(new XylSourceLocation(line, column), error.GetLocation(source));
    }

    [Fact]
    public void ExternalValueHasNoSourceLocation()
    {
        var error = Assert.Throws<XylException>(() => XylValue.FromNumber(double.NaN));
        Assert.Equal(-1, error.Position);
        Assert.Null(error.GetLocation("1"));
    }

    [Fact]
    public void TracedEvaluationErrorLocation()
    {
        const string source = "1 +\r\n  sqrt(-1)";
        var result = XylExpression.Parse(source).EvaluateTraced();
        var error = Assert.IsType<XylException>(result.Error);
        Assert.Equal<XylSourceLocation?>(new XylSourceLocation(2, 3), error.GetLocation(source));
    }
}