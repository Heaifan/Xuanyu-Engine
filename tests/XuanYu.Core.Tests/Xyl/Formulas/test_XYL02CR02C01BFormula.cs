using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02CR02C01BFormula
{
    [Fact]
    public void PreviewUsesActualPrecedenceAndFraction()
    {
        var node = XylMathPreview.Parse("a / (b + 1)");
        Assert.Equal(XylMathKind.Fraction, node.Kind);
        Assert.Equal("a", node.Children[0].Text);
        Assert.Equal(XylMathKind.Sequence, node.Children[1].Kind);
        Assert.Equal(2d, XylExpression.Parse("a / (b + 1)").Evaluate(new Dictionary<string, XylValue>
            { ["a"] = XylValue.FromNumber(6), ["b"] = XylValue.FromNumber(2) }).AsNumber());
    }
    [Fact]
    public void PreviewHandlesExponentRadicalAndNamedConstant()
    {
        Assert.Equal(XylMathKind.Power, XylMathPreview.Parse("exp(-2)").Kind);
        Assert.Equal(XylMathKind.Radical, XylMathPreview.Parse("sqrt(pi)").Kind);
        Assert.Equal("π", XylMathPreview.Parse("sqrt(pi)").Children[0].Text);
        Assert.Equal(XylMathKind.Power, XylMathPreview.Parse("2^3^2").Kind);
    }
    [Fact]
    public void PreviewReportsRealParserErrors()
    {
        Assert.Throws<XylException>(() => XylMathPreview.Parse("a + ("));
        Assert.Throws<XylException>(() => XylMathPreview.Parse("unknown(1)"));
        Assert.Throws<XylException>(() => XylMathPreview.Parse("sqrt(1,2)"));
    }
    [Fact]
    public void EveryPublishedFunctionExecutesInExistingEvaluator()
    {
        foreach (var function in XylFormulaCatalog.Functions)
        {
            string args = function.Name switch
            {
                "if" => "true, 1, 0",
                "log" => "2, 2",
                "inverseLerp" => "0, 2, 1",
                "wrap" or "uniformPdf" or "uniformCdf" => "2, 0, 4",
                "normalQuantile" => "0.5, 0, 1",
                _ => string.Join(",", Enumerable.Repeat("1", function.Arity))
            };
            string source = $"{function.Name}({args})";
            Assert.False(XylExpression.Parse(source).Evaluate().IsBoolean);
            Assert.NotNull(XylMathPreview.Parse(source));
        }
    }
}