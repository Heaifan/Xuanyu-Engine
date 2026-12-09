using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02DR02B02
{
    [Fact]
    public void ScatterReadsRealInputsAndSkipsFailedSamples()
    {
        var model = XylCompiledModel.Compile(new("倒数", [new("x", N(1))], [new("y", "1/x")]));
        var inputs = new Dictionary<string, XylExperimentInput>
        { ["x"] = new XylExperimentInput.Sequence([N(2), N(0), N(-4)]) };
        Guid id = Guid.NewGuid();
        var result = XylExperimentRunner.Run(XylExperimentPlan.Create(new(),
            [new(null, id, model, inputs), new(null, id, model, inputs)], 42, 6));
        var points = XylExperimentDistribution.Scatter(result, id, "x", "y");
        Assert.Equal(new[] { 0, 0, 1, 1 }, points.Select(p => p.CaseIndex));
        Assert.Equal(new[] { 1, 3, 1, 3 }, points.Select(p => p.SampleIndex));
        Assert.Equal(new[] { 2d, -4d, 2d, -4d }, points.Select(p => p.X));
        Assert.Equal(new[] { .5, -.25, .5, -.25 }, points.Select(p => p.Y));
        Assert.Empty(XylExperimentDistribution.Scatter(result, id, "missing", "y"));
    }

    [Fact]
    public void SharedBinsUseRightOpenIntervalsExceptFinalBin()
    {
        var model = XylCompiledModel.Compile(new("测试", [new("x", N(0))], [new("y", "x")]));
        var inputs = new Dictionary<string, XylExperimentInput> { ["x"] = new XylExperimentInput.Range(0, 4, 1) };
        Guid id = Guid.NewGuid();
        var result = XylExperimentRunner.Run(XylExperimentPlan.Create(new(), [new(null, id, model, inputs)], 1, 5));
        var values = Assert.Single(XylExperimentPlotSeries.Read(result, id, "y")).Values.Select(v => v!.Value).ToArray();
        var edges = XylExperimentDistribution.BinEdges(values, 2);
        Assert.Equal(new[] { 0d, 2d, 4d }, edges);
        var bins = XylExperimentDistribution.Histogram(values, edges);
        Assert.Equal(new[] { 2, 3 }, bins.Select(b => b.Count));
        Assert.Equal(new[] { 0, 1 }, XylExperimentDistribution.Histogram([4d], edges).Select(b => b.Count));
    }

    [Fact]
    public void ConstantAndEmptyDistributionsAreDefined()
    {
        var edges = XylExperimentDistribution.BinEdges([9d, 9d], 10);
        Assert.Equal(2, edges.Count);
        Assert.Equal(2, Assert.Single(XylExperimentDistribution.Histogram([9d, 9d], edges)).Count);
        Assert.Empty(XylExperimentDistribution.BinEdges([], 10));
        Assert.Empty(XylExperimentDistribution.Histogram([], []));
    }

    private static XylValue N(double value) => XylValue.FromNumber(value);
}