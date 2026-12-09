using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR01C02AF01
{
    [Fact]
    public void EffectiveBindingsAndResultsFollowExplicitAndAutomaticInputs()
    {
        var session = new XylExperimentSession();
        var first = new XylExperimentObject(Guid.NewGuid(), "甲", [new(Guid.NewGuid(), "属性01", XylValue.FromNumber(2))]);
        var second = new XylExperimentObject(Guid.NewGuid(), "乙", [new(Guid.NewGuid(), "属性01", XylValue.FromNumber(5))]);
        session.AddObject(Guid.NewGuid(), first); session.AddObject(Guid.NewGuid(), second);
        Guid model = Guid.NewGuid();
        session.AddModel(new(model, "Double", XylCompiledModel.Compile(new("Double",
            [new("x", XylValue.FromNumber(3))], [new("y", "3*x")]))));
        var a = new XylExperimentPair(first.Id, model); var b = new XylExperimentPair(second.Id, model);
        var inputA = new XylExperimentInput.Bound(first.Id, first.Properties[0].Id);
        var inputB = new XylExperimentInput.Bound(second.Id, second.Properties[0].Id);

        void Results(double expectedA, double expectedB)
        {
            var samples = XylExperimentRunner.Run(session.Plan()).Samples;
            Assert.Equal(2, samples.Count);
            Assert.Equal(expectedA, samples.Single(s => s.ObjectId == first.Id).Outputs!["y"].AsNumber());
            Assert.Equal(expectedB, samples.Single(s => s.ObjectId == second.Id).Outputs!["y"].AsNumber());
        }
        Assert.False(session.EffectiveInputsFor(a).ContainsKey("x"));
        Assert.False(session.EffectiveInputsFor(b).ContainsKey("x")); Results(9, 9);
        session.SetInput(a, "x", inputA); session.SetInput(b, "x", inputB);
        Assert.Equal(inputA, Assert.IsType<XylExperimentInput.Bound>(session.EffectiveInputsFor(a)["x"]));
        Assert.Equal(inputB, Assert.IsType<XylExperimentInput.Bound>(session.EffectiveInputsFor(b)["x"])); Results(6, 15);
        session.SetInput(a, "x", new XylExperimentInput.Fixed(XylValue.FromNumber(10))); Results(30, 15);
        Assert.IsType<XylExperimentInput.Fixed>(session.EffectiveInputsFor(a)["x"]);
        session.ResetInput(a, "x"); session.ResetInput(b, "x"); Results(9, 9);
        session.EditObjectMaterial(first.Id, d => d.EditProperty(first.Id, first.Properties[0].Id, p => p with { Name = "x" }));
        session.EditObjectMaterial(second.Id, d => d.EditProperty(second.Id, second.Properties[0].Id, p => p with { Name = "x" }));
        Assert.Equal(inputA, Assert.IsType<XylExperimentInput.Bound>(session.EffectiveInputsFor(a)["x"]));
        Assert.Equal(inputB, Assert.IsType<XylExperimentInput.Bound>(session.EffectiveInputsFor(b)["x"])); Results(6, 15);
        Assert.Empty(session.InputsFor(a)); Assert.Empty(session.InputsFor(b));
        Assert.Equal("属性01", first.Properties[0].Name); Assert.Equal("属性01", second.Properties[0].Name);
    }
}