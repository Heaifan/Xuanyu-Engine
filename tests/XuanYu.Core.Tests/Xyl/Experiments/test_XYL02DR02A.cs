using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02DR02A
{
    [Fact]
    public void NumericSummaryAndBooleanSummaryUseRealModelOutputs()
    {
        var model = XylCompiledModel.Compile(new("统计测试", [new("x", N(0)),
            new("flag", XylValue.FromBoolean(false))],
            [new("y", "x"), new("ok", "flag", true)]));
        var inputs = new Dictionary<string, XylExperimentInput>
        {
            ["x"] = new XylExperimentInput.Range(1, 4, 1),
            ["flag"] = new XylExperimentInput.Sequence([
                XylValue.FromBoolean(false), XylValue.FromBoolean(true)])
        };
        var result = Run([new(null, Guid.NewGuid(), model, inputs)]);
        var report = XylExperimentStatistics.Calculate(result);
        var group = Assert.Single(report.Groups);
        var number = Assert.Single(group.Numeric);
        Assert.Equal("y", number.Name);
        Assert.Equal(8, number.Count);
        Assert.Equal(1d, number.Minimum);
        Assert.Equal(4d, number.Maximum);
        Assert.Equal(2.5d, number.Mean);
        Assert.Equal(2.5d, number.Median);
        Assert.Equal(1.75d, number.FirstQuartile);
        Assert.Equal(3.25d, number.ThirdQuartile);
        Assert.Equal(Math.Sqrt(1.25), number.PopulationStandardDeviation, 12);
        var flag = Assert.Single(group.Boolean);
        Assert.Equal("ok", flag.Name);
        Assert.Equal(4, flag.TrueCount);
        Assert.Equal(4, flag.FalseCount);
        Assert.Equal(0.5d, flag.TrueRatio);
        Assert.Equal(8, report.Succeeded);
    }

    [Fact]
    public void CaseAndCombinationGroupingNeverMixSeparateCases()
    {
        var model = XylCompiledModel.Compile(new("分组", [new("x", N(0))], [new("y", "x")]));
        var modelId = Guid.NewGuid();
        var inputs = new Dictionary<string, XylExperimentInput>
        { ["x"] = new XylExperimentInput.Range(1, 2, 1) };
        var cases = new XylExperimentCase[] { new(null, modelId, model, inputs, 2),
            new(null, modelId, model, new Dictionary<string, XylExperimentInput>(), 2) };
        var result = Run(cases);
        var grouped = XylExperimentStatistics.Calculate(result);
        Assert.Equal(2, grouped.Groups.Count);
        Assert.All(grouped.Groups, group => Assert.Null(group.CombinationIndex));
        Assert.Equal(1.5d, Assert.Single(grouped.Groups[0].Numeric).Mean);
        Assert.Equal(0d, Assert.Single(grouped.Groups[1].Numeric).Mean);
        var split = XylExperimentStatistics.Calculate(result, splitByCombination: true);
        Assert.Equal(3, split.Groups.Count);
        Assert.Equal(new[] { 0, 0, 1 }, split.Groups.Select(group => group.CaseIndex));
        Assert.Equal(new int?[] { 0, 1, 0 }, split.Groups.Select(group => group.CombinationIndex));
        Assert.All(split.Groups, group => Assert.Equal(2, group.Completed));
        Assert.All(split.Groups, group => Assert.Equal(0d,
            Assert.Single(group.Numeric).PopulationStandardDeviation));
        Assert.Equal(6, split.Succeeded);
    }

    private static XylExperimentResult Run(IReadOnlyList<XylExperimentCase> cases) =>
        XylExperimentRunner.Run(XylExperimentPlan.Create(new(), cases, 42, 100));

    private static XylValue N(double value) => XylValue.FromNumber(value);
}