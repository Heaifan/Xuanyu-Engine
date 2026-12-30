using System.Linq.Expressions;
using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYLFunctionLibraryDistributions
{
    [InlineData("normalPdf(0, 0, 1)", 0.3989422804014327)]
    [InlineData("normalCdf(0, 0, 1)", 0.5)]
    [InlineData("normalSf(0, 0, 1)", 0.5)]
    [InlineData("normalQuantile(0.5, 0, 1)", 0)]
    [InlineData("binomialPmf(2, 4, 0.5)", 0.375)]
    [InlineData("binomialCdf(2, 4, 0.5)", 0.6875)]
    [InlineData("poissonPmf(0, 2)", 0.1353352832366127)]
    [InlineData("poissonCdf(1, 2)", 0.4060058497098381)]
    [Theory]
    [InlineData("exponentialPdf(0, 2)", 2)]
    [InlineData("exponentialPdf(-1, 2)", 0)]
    [InlineData("exponentialCdf(0, 2)", 0)]
    [InlineData("exponentialCdf(1, 1)", 0.6321205588285577)]
    [InlineData("uniformPdf(2, 0, 4)", 0.25)]
    [InlineData("uniformPdf(5, 0, 4)", 0)]
    [InlineData("uniformCdf(2, 0, 4)", 0.5)]
    [InlineData("uniformCdf(5, 0, 4)", 1)]
    [InlineData("factorial(0)", 1)]
    [InlineData("factorial(5)", 120)]
    [InlineData("permutation(5, 3)", 60)]
    [InlineData("combination(5, 3)", 10)]
    [InlineData("combination(52, 5)", 2598960)]
    [InlineData("combination(3, 4)", 0)]
    [InlineData("permutation(3, 0)", 1)]
    public void Numeric(string source, double expected)
    {
        var expression = XylExpression.Parse(source);
        Assert.Equal(expected, expression.Evaluate().AsNumber(), 12);
        Assert.Equal(expected, Compile(expression)().AsNumber(), 12);
    }

    [Theory]
    [InlineData("normalPdf(0, 0, 0)")]
    [InlineData("normalQuantile(0, 0, 1)")]
    [InlineData("binomialPmf(1, 4, 1.5)")]
    [InlineData("poissonPmf(1.5, 2)")]
    [InlineData("exponentialPdf(1, 0)")]
    [InlineData("exponentialCdf(1, -1)")]
    [InlineData("uniformPdf(1, 2, 2)")]
    [InlineData("uniformCdf(1, 2, 0)")]
    [InlineData("factorial(171)")]
    [InlineData("factorial(-1)")]
    [InlineData("combination(5, 1.5)")]
    [InlineData("permutation(5, -1)")]
    public void Invalid(string source)
    {
        var expression = XylExpression.Parse(source);
        Assert.Throws<XylException>(() => expression.Evaluate());
        Assert.Throws<XylException>(() => Compile(expression)());
    }

    private static Func<XylValue> Compile(XylExpression expression) =>
        Expression.Lambda<Func<XylValue>>(XylExpressionCompiler.Build(expression,
            (_, _) => throw new InvalidOperationException())).Compile();
}
