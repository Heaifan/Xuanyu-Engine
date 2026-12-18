using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02DR01AExecution
{
    [Fact]
    public void RandomSeedReplaysAndCancellationKeepsCompletedPrefix()
    {
        var model = XylCompiledModel.Compile(new("测试", [new("x", N(0))], [new("y", "x*2")]));
        var inputs = new Dictionary<string, XylExperimentInput> { ["x"] = new XylExperimentInput.Uniform(2, 4) };
        var cases = new XylExperimentCase[] { new(null, Guid.NewGuid(), model, inputs, 8) };
        var plan = XylExperimentPlan.Create(new(), cases, 123, 8);
        var full = XylExperimentRunner.Run(plan);
        var replay = XylExperimentRunner.Run(plan);
        Assert.Equal(full.Samples.Select(s => s.Inputs["x"]), replay.Samples.Select(s => s.Inputs["x"]));
        Assert.All(full.Samples, s => Assert.InRange(s.Inputs["x"].AsNumber(), 2d, 4d));
        Assert.True(full.Samples.Select(s => s.Inputs["x"]).Distinct().Count() > 1);
        using var cancel = new CancellationTokenSource();
        var progress = new List<int>();
        var partial = XylExperimentRunner.Run(plan, cancel.Token, p =>
        {
            progress.Add(p.Completed);
            Assert.Equal(8, p.Total);
            if (p.Completed == 3) cancel.Cancel();
        });
        Assert.True(partial.Cancelled);
        Assert.Equal(new[] { 0, 1, 2, 3 }, progress);
        Assert.Equal(full.Samples.Take(3).Select(s => s.Inputs["x"]), partial.Samples.Select(s => s.Inputs["x"]));
        Assert.Empty(XylExperimentRunner.Run(plan, cancel.Token).Samples);
        Assert.False(full.Cancelled);
    }

    [Fact]
    public void ModelErrorIsRecordedAndNextSampleRuns()
    {
        var model = XylCompiledModel.Compile(new("倒数", [new("x", N(1))], [new("y", "1/x")]));
        var inputs = new Dictionary<string, XylExperimentInput>
        { ["x"] = new XylExperimentInput.Sequence([N(1), N(0), N(2)]) };
        var plan = XylExperimentPlan.Create(new(), [new(null, Guid.NewGuid(), model, inputs)], 1, 3);
        var result = XylExperimentRunner.Run(plan);
        Assert.True(result.Samples[0].Succeeded);
        Assert.False(result.Samples[1].Succeeded);
        Assert.Null(result.Samples[1].Outputs);
        Assert.False(string.IsNullOrWhiteSpace(result.Samples[1].Error));
        Assert.Equal(0d, result.Samples[1].Inputs["x"].AsNumber());
        Assert.Equal(0.5d, result.Samples[2].Outputs!["y"].AsNumber());
    }

    [Fact]
    public void RejectsInvalidConfigurationBeforeRunning()
    {
        var model = XylCompiledModel.Compile(new("测试", [new("x", N(1))], [new("y", "x")]));
        var inputs = new Dictionary<string, XylExperimentInput> { ["x"] = new XylExperimentInput.Range(1, 100, 1) };
        var cases = new XylExperimentCase[] { new(null, Guid.NewGuid(), model, inputs) };
        Assert.Throws<XylModelException>(() => XylExperimentPlan.Create(new(), cases, 0, 10));
        inputs["x"] = new XylExperimentInput.Range(1, 2, 0);
        Assert.Throws<XylModelException>(() => XylExperimentPlan.Create(new(), cases, 0, 10));
        inputs["x"] = new XylExperimentInput.Fixed(XylValue.FromBoolean(true));
        Assert.Throws<XylModelException>(() => XylExperimentPlan.Create(new(), cases, 0, 10));
        inputs["x"] = new XylExperimentInput.Bound(Guid.NewGuid(), Guid.NewGuid());
        Assert.Throws<XylModelException>(() => XylExperimentPlan.Create(new(), cases, 0, 10));
    }

    private static XylValue N(double value) => XylValue.FromNumber(value);
}