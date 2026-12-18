using XuanYu.Core.Xyl;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.Simulation.Tests;

public sealed partial class test_XYR02R01C03B04R02
{
    [Theory]
    [InlineData("abs(-x)")]
    [InlineData("min(x,y)")]
    [InlineData("max(x,y)")]
    [InlineData("clamp(x,1,4)")]
    [InlineData("floor(x/3)")]
    [InlineData("ceil(x/3)")]
    [InlineData("round(2.5)+round(3.5)")]
    [InlineData("lerp(x,y,0.25)")]
    [InlineData("pow(x,y)")]
    [InlineData("sqrt(x)")]
    [InlineData("exp(x)")]
    [InlineData("ln(x)")]
    [InlineData("log10(x)")]
    [InlineData("sin(x)")]
    [InlineData("cos(x)")]
    [InlineData("tan(x)")]
    [InlineData("asin(0.5)")]
    [InlineData("acos(0.5)")]
    [InlineData("atan(x)")]
    [InlineData("atan2(y,x)")]
    [InlineData("degrees(x)")]
    [InlineData("radians(x)")]
    [InlineData("if(x>5,max(x,y),min(x,y))")]
    public void BuiltinFunctionsMatchRealEvaluator(string source)
    {
        var expression = XylExpression.Parse(source);
        var layout = Layout(source);
        var run = XyrCompiledExpression.Compile(expression, layout);
        foreach (var inputs in new[] { Inputs(8), Inputs(2) })
            AssertValue(expression.Evaluate(inputs), run(layout.Bind(inputs)));
    }

    [Fact]
    public void CompiledDelegateReadsCurrentSlotValues()
    {
        const string source = "if(flag,x,y)";
        var layout = Layout(source);
        var run = XyrCompiledExpression.Compile(XylExpression.Parse(source), layout);
        var slots = layout.Bind(Inputs(8));
        Assert.Equal(2d, run(slots).AsNumber());
        slots.Write(layout.IndexOf("flag"), XylValue.FromBoolean(true));
        Assert.Equal(8d, run(slots).AsNumber());
        slots.Write(layout.IndexOf("x"), XylValue.FromNumber(12));
        Assert.Equal(12d, run(slots).AsNumber());
    }
}