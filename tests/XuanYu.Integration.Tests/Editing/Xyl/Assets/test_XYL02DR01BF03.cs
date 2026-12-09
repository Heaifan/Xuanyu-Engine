using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR01BF03
{
    [Fact]
    public void MatchingObjectsRunWithoutManualConfigurationAndOverridesWin()
    {
        var session = new XylExperimentSession();
        var a = Object("甲", "x", 2, "m"); var b = Object("乙", "x", 5, "m");
        session.AddObject(Guid.NewGuid(), a); session.AddObject(Guid.NewGuid(), b);
        Guid id = AddModel(session);
        Assert.Equal(new double[] { 6, 15 }, Outputs(session));
        var pair = new XylExperimentPair(a.Id, id);
        Assert.IsType<XylExperimentInput.Bound>(session.EffectiveInputsFor(pair)["x"]);
        Assert.Empty(session.State.Inputs);
        session.SetInput(pair, "x", new XylExperimentInput.Default());
        Assert.Equal(new double[] { 9, 15 }, Outputs(session));
        session.SetInput(pair, "x", new XylExperimentInput.Fixed(XylValue.FromNumber(4)));
        Assert.Equal(new double[] { 12, 15 }, Outputs(session));
        session.ResetInput(pair, "x"); Assert.Equal(new double[] { 6, 15 }, Outputs(session));
        Assert.True(session.History(false)); Assert.Equal(new double[] { 12, 15 }, Outputs(session));
        Assert.True(session.History(true)); Assert.Equal(new double[] { 6, 15 }, Outputs(session));
        session.SetProperty(a.Id, a.Properties[0].Id, XylValue.FromNumber(7));
        Assert.Equal(new double[] { 21, 15 }, Outputs(session));
    }

    [Fact]
    public void NonMatchingNameUnitOrTypeFallsBackToDefaultAndModelOnlyStillWorks()
    {
        var session = new XylExperimentSession(); AddModel(session);
        Assert.Equal(new double[] { 9 }, Outputs(session));
        var wrongName = Object("甲", "other", 10, "m"); var wrongUnit = Object("乙", "x", 10, "s");
        var wrongType = new XylExperimentObject(Guid.NewGuid(), "丙", [new(Guid.NewGuid(), "x", XylValue.FromBoolean(true), "m")]);
        session.AddObject(Guid.NewGuid(), wrongName); session.AddObject(Guid.NewGuid(), wrongUnit); session.AddObject(Guid.NewGuid(), wrongType);
        Assert.Equal(new double[] { 9, 9, 9 }, Outputs(session));
    }

    private static Guid AddModel(XylExperimentSession session)
    {
        Guid id = Guid.NewGuid();
        session.AddModel(new(id, "Triple", XylCompiledModel.Compile(new("模型",
            [new("x", XylValue.FromNumber(3), "m")], [new("y", "3*x")]))));
        return id;
    }
    private static XylExperimentObject Object(string name, string property, double value, string unit) =>
        new(Guid.NewGuid(), name, [new(Guid.NewGuid(), property, XylValue.FromNumber(value), unit)]);
    private static double[] Outputs(XylExperimentSession session) => XylExperimentRunner.Run(session.Plan()).Samples
        .Select(s => s.Outputs!["y"].AsNumber()).ToArray();
}