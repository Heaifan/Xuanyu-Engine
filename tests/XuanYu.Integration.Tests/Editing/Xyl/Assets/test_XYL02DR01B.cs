using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR01B
{
    [Fact]
    public void RealAssetsRemainUnchangedWhileExperimentEditsAndRuns()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var p = new XylExperimentProperty(Guid.NewGuid(), "系数", XylValue.FromNumber(2));
        var o = new XylExperimentObject(Guid.NewGuid(), "甲", [p]);
        string objectPath = resources.CreateXylObject("甲", o);
        string modelPath = resources.CreateXylMathModel("Double", new("模型", [new("x", XylValue.FromNumber(3))],
            [new("y", "x*2")], ["y"], new Dictionary<string, Guid>()));
        string originalObject = File.ReadAllText(objectPath), originalModel = File.ReadAllText(modelPath);
        var session = new XylExperimentSession(); session.AddObject(resources, objectPath); session.AddModel(resources, modelPath);
        var loaded = Assert.Single(session.State.Objects).Object;
        var model = Assert.Single(session.State.Models);
        var pair = new XylExperimentPair(loaded.Id, model.AssetId);
        session.SetProperty(loaded.Id, loaded.Properties[0].Id, XylValue.FromNumber(7));
        session.SetInput(pair, "x", new XylExperimentInput.Bound(loaded.Id, loaded.Properties[0].Id));
        session.Configure(42, 2, 100);
        var state = session.State; var result = XylExperimentRunner.Run(session.Plan()); session.AcceptResult(state, result);
        Assert.Equal(2, result.Samples.Count); Assert.All(result.Samples, s => Assert.Equal(14d, s.Outputs!["y"].AsNumber()));
        Assert.Equal(originalObject, File.ReadAllText(objectPath)); Assert.Equal(originalModel, File.ReadAllText(modelPath));
        session.RenameObject(loaded.Id, "实验甲"); Assert.True(session.ResultIsStale);
        Assert.True(session.History(false)); Assert.False(session.ResultIsStale);
        Assert.True(session.History(true)); Assert.True(session.ResultIsStale);
        Assert.Same(result, session.Result); session.Reset(); Assert.Empty(session.State.Objects); Assert.Empty(session.State.Models); Assert.Null(session.Result);
    }
    [Fact]
    public void PairOverridesAreIndependentAndRemovalDoesNotLeaveDanglingBinding()
    {
        var session = new XylExperimentSession();
        var a = new XylExperimentObject(Guid.NewGuid(), "甲", [new(Guid.NewGuid(), "系数", XylValue.FromNumber(2))]);
        var b = new XylExperimentObject(Guid.NewGuid(), "乙", [new(Guid.NewGuid(), "系数", XylValue.FromNumber(3))]);
        session.AddObject(Guid.NewGuid(), a); session.AddObject(Guid.NewGuid(), b);
        var model = XylCompiledModel.Compile(new("Double", [new("x", XylValue.FromNumber(1))], [new("y", "x*2")]));
        Guid id = Guid.NewGuid(); session.AddModel(new(id, "Double", model));
        session.SetInput(new(a.Id, id), "x", new XylExperimentInput.Range(1, 2, 1));
        session.SetInput(new(b.Id, id), "x", new XylExperimentInput.Bound(a.Id, a.Properties[0].Id));
        Assert.Equal(new double[] { 2, 4, 4 }, XylExperimentRunner.Run(session.Plan()).Samples.Select(s => s.Outputs!["y"].AsNumber()));
        session.RemoveObject(a.Id); Assert.Equal(2d, Assert.Single(XylExperimentRunner.Run(session.Plan()).Samples).Outputs!["y"].AsNumber());
        Assert.True(session.History(false)); Assert.Equal(3, session.Plan().PlannedRuns);
        session.RemoveModel(id); Assert.Empty(session.State.Inputs); Assert.Empty(session.State.Models);
    }
}