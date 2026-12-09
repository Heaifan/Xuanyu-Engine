using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR01C03A
{
    [Fact]
    public void MixedRemovalRestoresBindingsAndResultsWithOneUndo()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var a = new XylExperimentObject(Guid.NewGuid(), "A", [new(Guid.NewGuid(), "x", XylValue.FromNumber(2))]);
        var b = new XylExperimentObject(Guid.NewGuid(), "B", [new(Guid.NewGuid(), "x", XylValue.FromNumber(5))]);
        string path = resources.CreateXylObject("A", a); string before = File.ReadAllText(path);
        var session = new XylExperimentSession(); session.AddObject(resources, path); session.AddObject(Guid.NewGuid(), b);
        a = session.State.Objects[0].Object;
        var definition = XylMathModelJson.Deserialize("""{"name":"Triple","inputs":{"x":3},"formulas":{"y":"3*x"},"outputs":["y"]}""");
        string modelPath = resources.CreateXylMathModel("Triple", definition); string modelBefore = File.ReadAllText(modelPath);
        session.AddModel(resources, modelPath); Guid removedModel = session.State.Models[0].AssetId;
        Guid keptModel = Guid.NewGuid();
        session.AddModel(new(keptModel, "Other", XylCompiledModel.Compile(new("Other", [new("x", XylValue.FromNumber(3))], [new("y", "3*x")]))));
        var pair = new XylExperimentPair(b.Id, keptModel);
        session.SetInput(pair, "x", new XylExperimentInput.Bound(a.Id, a.Properties[0].Id));
        session.SetInput(new(a.Id, removedModel), "x", new XylExperimentInput.Fixed(XylValue.FromNumber(10)));
        var baseline = session.State;
        var result = XylExperimentRunner.Run(session.Plan()); session.AcceptResult(baseline, result);
        Assert.Equal(4, result.Samples.Count); Assert.All(result.Samples, sample => Assert.True(sample.Succeeded));
        session.RemoveMaterials([a.Id], [removedModel]);
        Assert.Equal(b.Id, Assert.Single(session.State.Objects).Object.Id);
        Assert.Equal(keptModel, Assert.Single(session.State.Models).AssetId);
        Assert.Empty(session.InputsFor(pair));
        Assert.DoesNotContain(session.State.Inputs.Keys, p => p.ObjectId == a.Id || p.ModelId == removedModel);
        Assert.Equal(15d, Assert.Single(XylExperimentRunner.Run(session.Plan()).Samples).Outputs!["y"].AsNumber());
        Assert.Same(result, session.Result); Assert.True(session.ResultIsStale);
        var removed = session.State;
        Assert.True(session.History(false)); Assert.Same(baseline, session.State); Assert.False(session.ResultIsStale);
        Assert.True(session.History(true)); Assert.Same(removed, session.State);
        Assert.Equal(before, File.ReadAllText(path)); Assert.Equal(modelBefore, File.ReadAllText(modelPath));
    }

    [Fact]
    public void EmptyRemovalDoesNotCreateHistoryAndRemoveAllIsAtomic()
    {
        var session = new XylExperimentSession(); var id = Guid.NewGuid();
        session.AddObject(Guid.NewGuid(), new(id, "A", []));
        Guid model = Guid.NewGuid();
        session.AddModel(new(model, "Triple", XylCompiledModel.Compile(new("Triple", [new("x", XylValue.FromNumber(3))], [new("y", "3*x")]))));
        var before = session.State;
        session.RemoveMaterials([], []); Assert.Same(before, session.State);
        session.RemoveMaterials([id], [model]); Assert.Empty(session.State.Objects); Assert.Empty(session.State.Models);
        Assert.True(session.History(false)); Assert.Same(before, session.State);
        Assert.True(session.History(true)); Assert.Empty(session.State.Objects); Assert.Empty(session.State.Models);
    }
}