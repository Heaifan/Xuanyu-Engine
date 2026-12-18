using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02CR02C03Dependencies
{
    [Fact]
    public void DecayReferencesUseActualSyntaxTree()
    {
        const string formula = "a * exp(-k * t)";
        Assert.Equal(new[] { "a", "k", "t" }, XylExpressionDependencies.Read(formula));
        Assert.Equal(100 * Math.Exp(-1.5), XylExpression.Parse(formula).Evaluate(new Dictionary<string, XylValue>
        { ["a"] = XylValue.FromNumber(100), ["k"] = XylValue.FromNumber(.3), ["t"] = XylValue.FromNumber(5) }).AsNumber(), 12);
    }
    [Fact]
    public void ConstantsFunctionsAndRepeatedVariablesAreNotPorts()
    {
        Assert.Equal(new[] { "a", "b" }, XylExpressionDependencies.Read("if(a > 0, sqrt(a) + pi, b * e)"));
        Assert.Empty(XylExpressionDependencies.Read("2^3 + sin(pi)"));
    }
    [Fact]
    public void BothConditionalBranchesAppearInGraphAndInvalidSyntaxFails()
    {
        Assert.Equal(new[] { "flag", "left", "right" }, XylExpressionDependencies.Read("if(flag,left,right)"));
        Assert.Throws<XylException>(() => XylExpressionDependencies.Read("a + ("));
    }
}