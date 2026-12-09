using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02DR02AExecution
{
    [Fact]
    public void FailedSamplesAreCountedWithoutReplacingOutputWithZero()
    {
        var result = XylExperimentRunner.Run(Plan());
        var report = XylExperimentStatistics.Calculate(result);
        Assert.Equal(3, report.PlannedRuns);
        Assert.Equal(3, report.Completed);
        Assert.Equal(1, report.Failed);
        Assert.Equal(2, report.Succeeded);
        var summary = Assert.Single(Assert.Single(report.Groups).Numeric);
        Assert.Equal(2, summary.Count);
        Assert.Equal(0.5d, summary.Minimum);
        Assert.Equal(1d, summary.Maximum);
        Assert.Equal(0.75d, summary.Mean);
        var split = XylExperimentStatistics.Calculate(result, splitByCombination: true);
        var failure = split.Groups[1];
        Assert.Equal(1, failure.Failed);
        Assert.Equal(0, failure.Succeeded);
        Assert.Empty(failure.Numeric);
        Assert.Empty(failure.Boolean);
        Assert.Equal(0d, Assert.Single(split.Groups[0].Numeric).PopulationStandardDeviation);
    }

    [Fact]
    public void CancellationSummarizesCompletedPrefixOnly()
    {
        using var cancellation = new CancellationTokenSource();
        var plan = Plan();
        var result = XylExperimentRunner.Run(plan, cancellation.Token, progress =>
        {
            if (progress.Completed == 2) cancellation.Cancel();
        });
        var report = XylExperimentStatistics.Calculate(result, splitByCombination: true);
        Assert.True(report.Cancelled);
        Assert.Equal(42, report.Seed);
        Assert.Equal(3, report.PlannedRuns);
        Assert.Equal(2, report.Completed);
        Assert.Equal(1, report.Failed);
        Assert.Equal(2, report.Groups.Count);
        Assert.Equal(1d, Assert.Single(report.Groups[0].Numeric).Mean);
        var empty = XylExperimentStatistics.Calculate(XylExperimentRunner.Run(plan, cancellation.Token));
        Assert.True(empty.Cancelled);
        Assert.Equal(0, empty.Completed);
        Assert.Equal(0, empty.Succeeded);
        Assert.Empty(empty.Groups);
    }

    private static XylExperimentPlan Plan()
    {
        var model = XylCompiledModel.Compile(new("倒数", [new("x", N(1))], [new("y", "1/x")]));
        var inputs = new Dictionary<string, XylExperimentInput>
        { ["x"] = new XylExperimentInput.Sequence([N(1), N(0), N(2)]) };
        return XylExperimentPlan.Create(new(), [new(null, Guid.NewGuid(), model, inputs)], 42, 3);
    }

    private static XylValue N(double value) => XylValue.FromNumber(value);
}