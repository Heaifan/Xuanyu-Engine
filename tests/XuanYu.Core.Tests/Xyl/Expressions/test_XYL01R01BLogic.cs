using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL01R01BLogic
{
    [Theory]
    [InlineData("3 > 2", true)]
    [InlineData("3 >= 3", true)]
    [InlineData("3 < 2", false)]
    [InlineData("3 <= 3", true)]
    [InlineData("3 == 3", true)]
    [InlineData("3 != 3", false)]
    [InlineData("true == false", false)]
    [InlineData("true != false", true)]
    [InlineData("-0 == 0", true)]
    [InlineData("!false", true)]
    [InlineData("!!true", true)]
    [InlineData("true && false", false)]
    [InlineData("false || true", true)]
    [InlineData("true || false && false", true)]
    [InlineData("(true || false) && false", false)]
    [InlineData("2 + 3 * 4 >= 14 && !false", true)]
    [InlineData("2 < 3 == true", true)]
    [InlineData("false && missing", false)]
    [InlineData("true || missing", true)]
    [InlineData("false && (1 / 0 > 1)", false)]
    [InlineData("true || (1 / 0 > 1)", true)]
    [InlineData("if(false, missing, true)", true)]
    [InlineData("if(true, false, 1 / 0)", false)]
    public void BooleanExpression(string source, bool expected)
    {
        Assert.Equal(expected, XylExpression.Parse(source).Evaluate().AsBoolean());
    }

    [Theory]
    [InlineData("if(true, 10, 20)", 10)]
    [InlineData("if(false, 1 / 0, 20)", 20)]
    [InlineData("if(true, 10, missing)", 10)]
    [InlineData("if(2 < 3, if(false, 1, 2), 3)", 2)]
    [InlineData("2 * if(true, 3, 5) + 1", 7)]
    public void ConditionalNumber(string source, double expected)
    {
        Assert.Equal(expected, XylExpression.Parse(source).Evaluate().AsNumber());
    }

    [Fact]
    public void ReuseWithDifferentConditions()
    {
        var expression = XylExpression.Parse("if(启用, max(数值, 0), 0)");
        var variables = new Dictionary<string, XylValue>(StringComparer.Ordinal)
        {
            ["启用"] = XylValue.FromBoolean(true),
            ["数值"] = XylValue.FromNumber(12)
        };
        Assert.Equal(12d, expression.Evaluate(variables).AsNumber());
        variables["启用"] = XylValue.FromBoolean(false);
        variables.Remove("数值");
        Assert.Equal(0d, expression.Evaluate(variables).AsNumber());
    }
}