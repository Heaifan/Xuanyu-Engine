using XuanYu.Core.Xyl;
using Xunit;

namespace XuanYu.Core.Tests;

public sealed class test_XYL02DR01A
{
    [Fact]
    public void MatrixExecutesRealModelsAndFreezesBindings()
    {
        var objects = new XylExperimentObjects();
        var a = new XylExperimentObject(Guid.NewGuid(), "甲", [new(Guid.NewGuid(), "系数", N(2))]);
        var b = new XylExperimentObject(Guid.NewGuid(), "乙", [new(Guid.NewGuid(), "系数", N(3))]);
        objects.Add(a); objects.Add(b);
        var basic = XylCompiledModel.Compile(new("基础", [new("x", N(0)), new("k", N(1)), new("d", N(5))],
            [new("y", "x*k+d")]));
        var math = XylCompiledMathModel.Compile(XylMathModelJson.Deserialize(
            """{"name":"自由","inputs":{"x":0,"k":1,"d":5},"formulas":{"y":"x*k*2+d"},"outputs":["y"]}"""));
        var basicId = Guid.NewGuid(); var mathId = Guid.NewGuid();
        var cases = XylExperimentCase.Matrix([a.Id, b.Id], [new(basicId, basic), new(mathId, math)],
            (id, _) =>
            {
                Guid objectId = id ?? throw new InvalidOperationException("测试需要对象。");
                return new Dictionary<string, XylExperimentInput>
                {
                    ["x"] = new XylExperimentInput.Range(1, 2, 1),
                    ["k"] = new XylExperimentInput.Bound(objectId, objects.Get(objectId).Properties[0].Id)
                };
            });
        var plan = XylExperimentPlan.Create(objects, cases, 42, 100);
        Assert.Equal(8, plan.PlannedRuns);
        Assert.All(plan.Preview, p => Assert.Equal(2, p.ParameterCombinations));
        objects.Replace(a with { Properties = [a.Properties[0] with { Value = N(99) }] });
        var result = XylExperimentRunner.Run(plan);
        Assert.Equal(new double[] { 7, 9, 9, 13, 8, 11, 11, 17 },
            result.Samples.Select(s => s.Outputs!["y"].AsNumber()));
        Assert.All(result.Samples, s => Assert.Equal(5d, s.Inputs["d"].AsNumber()));
        Assert.Equal(a.Id, result.Samples[0].ObjectId);
        Assert.Equal(mathId, result.Samples[2].ModelId);
        Assert.Equal(99d, objects.Get(a.Id).Properties[0].Value.AsNumber());
        Assert.Equal(5d, basic.Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void TwoAxesAndRepeatsProduceCartesianProduct()
    {
        var model = XylCompiledModel.Compile(new("测试", [new("x", N(0)), new("k", N(0))],
            [new("y", "x+k")]));
        var sequence = new List<XylValue> { N(10), N(20) };
        var inputs = new Dictionary<string, XylExperimentInput>
        {
            ["x"] = new XylExperimentInput.Range(0.1, 0.3, 0.1),
            ["k"] = new XylExperimentInput.Sequence(sequence)
        };
        var plan = XylExperimentPlan.Create(new(), [new(null, Guid.NewGuid(), model, inputs, 2)], 9, 12);
        sequence[0] = N(999); inputs.Clear();
        var result = XylExperimentRunner.Run(plan);
        Assert.Equal(12, result.PlannedRuns);
        Assert.Equal(12, result.Samples.Count);
        Assert.Equal(10d, result.Samples[0].Inputs["k"].AsNumber());
        Assert.Equal(20d, result.Samples[2].Inputs["k"].AsNumber());
        Assert.Equal(0.3d, result.Samples[^1].Inputs["x"].AsNumber(), 12);
        Assert.Equal(1, result.Samples[1].RepeatIndex);
        Assert.Equal(5, result.Samples[^1].CombinationIndex);
    }

    [Fact]
    public void LegacyCompositeUsesSameRunner()
    {
        var basicId = Guid.NewGuid(); var stepId = Guid.NewGuid();
        var basic = XylCompiledModel.Compile(new("Double", [new("x", N(1))], [new("y", "x*2")]));
        var composite = XylCompiledCompositeModel.Compile(new("Legacy", [new("x", N(3))],
            [new(stepId, basicId, "Double", [new("x", new(null, "x"))])], [new("y", new(stepId, "y"))]),
            id => id == basicId ? basic : null);
        var inputs = new Dictionary<string, XylExperimentInput> { ["x"] = new XylExperimentInput.Fixed(N(7)) };
        var plan = XylExperimentPlan.Create(new(), [new(null, Guid.NewGuid(), composite, inputs)], 1, 1);
        Assert.Equal(14d, Assert.Single(XylExperimentRunner.Run(plan).Samples).Outputs!["y"].AsNumber());
    }

    private static XylValue N(double value) => XylValue.FromNumber(value);
}