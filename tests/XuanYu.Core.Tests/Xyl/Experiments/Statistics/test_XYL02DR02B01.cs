using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02DR02B01
{
    [Fact]
    public void SeriesKeepCaseOrderAndFailedSampleGaps()
    {
        var model = XylCompiledModel.Compile(new("倒数", [new("x", N(1))], [new("y", "1/x")]));
        var input = new Dictionary<string, XylExperimentInput>
        { ["x"] = new XylExperimentInput.Sequence([N(1), N(0), N(2)]) };
        Guid id = Guid.NewGuid(), other = Guid.NewGuid();
        var plan = XylExperimentPlan.Create(new(), [new(null, id, model, input),
            new(null, other, model, input), new(null, id, model, input)], 42, 9);
        var result = XylExperimentRunner.Run(plan);
        var series = XylExperimentPlotSeries.Read(result, id, "y");
        Assert.Equal(new[] { 0, 2 }, series.Select(s => s.CaseIndex));
        Assert.All(series, s => Assert.Equal(new double?[] { 1, null, 0.5 }, s.Values));
        Assert.Equal(1, Assert.Single(XylExperimentPlotSeries.Read(result, other, "y")).CaseIndex);
    }

    [Fact]
    public void BooleanAndMissingOutputsAreNotNumericAndCancellationKeepsPrefix()
    {
        var model = XylCompiledModel.Compile(new("测试", [new("x", N(1))],
            [new("y", "x*2"), new("flag", "x > 0", true)]));
        var inputs = new Dictionary<string, XylExperimentInput>
        { ["x"] = new XylExperimentInput.Range(1, 3, 1) };
        Guid id = Guid.NewGuid();
        var plan = XylExperimentPlan.Create(new(), [new(null, id, model, inputs, 2)], 42, 6);
        using var cancel = new CancellationTokenSource();
        var result = XylExperimentRunner.Run(plan, cancel.Token, p =>
        { if (p.Completed == 3) cancel.Cancel(); });
        Assert.True(result.Cancelled);
        Assert.Equal(new double?[] { 2, 2, 4 }, Assert.Single(
            XylExperimentPlotSeries.Read(result, id, "y")).Values);
        Assert.All(Assert.Single(XylExperimentPlotSeries.Read(result, id, "flag")).Values,
            value => Assert.Null(value));
        Assert.All(Assert.Single(XylExperimentPlotSeries.Read(result, id, "missing")).Values,
            value => Assert.Null(value));
        Assert.Empty(XylExperimentPlotSeries.Read(result, Guid.NewGuid(), "y"));
    }

    private static XylValue N(double value) => XylValue.FromNumber(value);
}