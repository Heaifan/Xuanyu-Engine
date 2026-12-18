using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02DR02B03
{
    [Fact]
    public void HeatmapKeepsCasesSeparateAndAggregatesRepeats()
    {
        var model = XylCompiledModel.Compile(new("二维", [new("a", N(1)), new("b", N(1))], [new("z", "a*b")]));
        var inputs = new Dictionary<string, XylExperimentInput> { ["a"] = new XylExperimentInput.Range(1, 3, 1),
            ["b"] = new XylExperimentInput.Range(1, 2, 1) };
        Guid id = Guid.NewGuid();
        var result = XylExperimentRunner.Run(XylExperimentPlan.Create(new(),
            [new(null, id, model, inputs, 2), new(null, id, model, inputs, 2)], 42, 24));
        var cells = XylExperimentMultivariate.Heatmap(result, id, "a", "b", "z").Cells;
        Assert.Equal(12, cells.Count);
        Assert.All(cells, c => { Assert.Equal(2, c.Count); Assert.Equal(c.X * c.Y, c.Mean); });
        Assert.Equal(6d, cells.Single(c => c.CaseIndex == 1 && c.X == 3 && c.Y == 2).Mean);
    }

    [Fact]
    public void CorrelationsUsePairedSuccessesAndReturnUndefinedForConstant()
    {
        var model = XylCompiledModel.Compile(new("线性", [new("a", N(1)), new("b", N(2))], [new("z", "-3*a+b")]));
        var inputs = new Dictionary<string, XylExperimentInput> { ["a"] = new XylExperimentInput.Range(1, 4, 1) };
        Guid id = Guid.NewGuid();
        var result = XylExperimentRunner.Run(XylExperimentPlan.Create(new(), [new(null, id, model, inputs)], 1, 4));
        var values = XylExperimentMultivariate.Correlations(result, id, ["a", "b"], "z");
        Assert.Equal(-1d, values[0].Coefficient!.Value, 12);
        Assert.Equal(4, values[0].Count); Assert.Null(values[1].Coefficient);
    }

    [Fact]
    public void FailedCoordinatesAreNotZeroFilled()
    {
        var model = XylCompiledModel.Compile(new("倒数", [new("a", N(1)), new("b", N(1))], [new("z", "b/a")]));
        var inputs = new Dictionary<string, XylExperimentInput> { ["a"] = new XylExperimentInput.Range(0, 2, 1) };
        Guid id = Guid.NewGuid();
        var result = XylExperimentRunner.Run(XylExperimentPlan.Create(new(), [new(null, id, model, inputs)], 1, 3));
        var map = XylExperimentMultivariate.Heatmap(result, id, "a", "b", "z");
        Assert.Equal(new[] { 0d, 1d, 2d }, map.XValues);
        var cells = map.Cells;
        Assert.Equal(2, cells.Count); Assert.DoesNotContain(cells, c => c.X == 0);
        var correlation = Assert.Single(XylExperimentMultivariate.Correlations(result, id, ["a"], "z"));
        Assert.Equal(2, correlation.Count); Assert.Equal(-1d, correlation.Coefficient!.Value, 12);
    }

    private static XylValue N(double value) => XylValue.FromNumber(value);
}