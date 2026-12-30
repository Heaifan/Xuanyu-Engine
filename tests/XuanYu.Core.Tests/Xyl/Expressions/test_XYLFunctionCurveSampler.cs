using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYLFunctionCurveSampler
{
    [Fact]
    public void SamplesExpressionAcrossRequestedRange()
    {
        var expression = XylExpression.Parse("x * x");
        var samples = XylCurveSampler.Sample(expression, new Dictionary<string, XylValue>(), "x", -1, 1, 3);
        Assert.Equal(new[] { -1d, 0d, 1d }, samples.Select(sample => sample.X));
        Assert.Equal(new double?[] { 1, 0, 1 }, samples.Select(sample => sample.Y));
        Assert.All(samples, sample => Assert.Null(sample.Error));
    }

    [Fact]
    public void KeepsInvalidDomainAsGaps()
    {
        var samples = XylCurveSampler.Sample(XylExpression.Parse("sqrt(x)"),
            new Dictionary<string, XylValue>(), "x", -1, 1, 3);
        Assert.Null(samples[0].Y);
        Assert.NotNull(samples[0].Error);
        Assert.Equal(0, samples[1].Y);
        Assert.Equal(1, samples[2].Y);
    }

    [Theory]
    [InlineData(double.NaN, 1, 10)]
    [InlineData(0, 0, 10)]
    [InlineData(0, 1, 1)]
    [InlineData(0, 1, 4097)]
    public void RejectsInvalidSamplingArguments(double minimum, double maximum, int count)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => XylCurveSampler.Sample(
            XylExpression.Parse("x"), new Dictionary<string, XylValue>(), "x", minimum, maximum, count));
    }
}
