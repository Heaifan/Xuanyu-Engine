using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;
using Xunit.Abstractions;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R02(ITestOutputHelper output)
{
    [Theory]
    [InlineData("x")]
    [InlineData("-x + +y")]
    [InlineData("x+y*3-2")]
    [InlineData("x/y+x%3")]
    [InlineData("2^3^2")]
    [InlineData("-2^2")]
    [InlineData("x>y && x>=y && y<x && y<=x")]
    [InlineData("x==8 || x!=y")]
    [InlineData("!flag && false==flag")]
    [InlineData("true!=flag")]
    [InlineData("if(x>5, x*2, y+1)")]
    [InlineData("false && missing>0")]
    [InlineData("true || missing>0")]
    [InlineData("if(true,7,1/0)")]
    [InlineData("if(false,unknown(1),7)")]
    [InlineData("if(true,7,sqrt(1,2))")]
    [InlineData("if(false,missing,0)")]
    [InlineData("z*2")]
    [InlineData("pi+e")]
    public void CompiledValuesMatchRealEvaluator(string source)
    {
        var expression = XylExpression.Parse(source);
        var layout = Layout(source);
        var run = XyrCompiledExpression.Compile(expression, layout);
        foreach (var inputs in new[] { Inputs(8), Inputs(2) })
            AssertValue(expression.Evaluate(inputs), run(layout.Bind(inputs)));
    }

    [Theory]
    [InlineData("missing+1")]
    [InlineData("x/0")]
    [InlineData("x%0")]
    [InlineData("1e308*2")]
    [InlineData("sqrt(-1)")]
    [InlineData("true+missing")]
    [InlineData("true==1")]
    [InlineData("true==missing")]
    [InlineData("1 && missing>0")]
    [InlineData("if(1,2,3)")]
    [InlineData("clamp(x,4,2)")]
    [InlineData("unknown(missing)")]
    [InlineData("sqrt(missing,2)")]
    [InlineData("min(true,missing)")]
    public void CompiledErrorsMatchRealEvaluator(string source)
    {
        var expression = XylExpression.Parse(source);
        var layout = Layout(source);
        var run = XyrCompiledExpression.Compile(expression, layout);
        var inputs = Inputs(8);
        var expected = Assert.Throws<XylException>(() => expression.Evaluate(inputs));
        var actual = Assert.Throws<XylException>(() => run(layout.Bind(inputs)));
        Assert.Equal(expected.Message, actual.Message);
        Assert.Equal(expected.Position, actual.Position);
    }

    private static XyrVariableSlotLayout Layout(string source) =>
        new(XylExpressionDependencies.Read(source));

    private static IReadOnlyDictionary<string, XylValue> Inputs(double x) =>
        new Dictionary<string, XylValue>(StringComparer.Ordinal)
        {
            ["x"] = XylValue.FromNumber(x),
            ["y"] = XylValue.FromNumber(2),
            ["z"] = XylValue.FromNumber(-0d),
            ["flag"] = XylValue.FromBoolean(false)
        };

    private static void AssertValue(XylValue expected, XylValue actual)
    {
        Assert.Equal(expected.IsBoolean, actual.IsBoolean);
        if (expected.IsBoolean) Assert.Equal(expected.AsBoolean(), actual.AsBoolean());
        else Assert.Equal(BitConverter.DoubleToInt64Bits(expected.AsNumber()),
            BitConverter.DoubleToInt64Bits(actual.AsNumber()));
    }
}