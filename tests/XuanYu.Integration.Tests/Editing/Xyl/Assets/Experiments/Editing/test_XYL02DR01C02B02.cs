using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR01C02B02
{
    [Fact]
    public void ObjectCopyAppliesOnceAndPreservesOriginalAndHistoricalResult()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var item = new XylExperimentObject(Guid.NewGuid(), "Object", [new(Guid.NewGuid(), "x", XylValue.FromNumber(2))]);
        string path = resources.CreateXylObject("Object", item); string before = File.ReadAllText(path);
        var session = new XylExperimentSession(); session.AddObject(resources, path);
        var material = session.State.Objects.Single(); Guid id = material.Object.Id; Guid property = material.Object.Properties.Single().Id;
        var model = XylCompiledModel.Compile(new("Triple", [new("x", XylValue.FromNumber(3))], [new("y", "3*x")]));
        session.AddModel(new(Guid.NewGuid(), "Triple", model));
        var baseline = session.State;
        var previous = XylExperimentRunner.Run(session.Plan()); session.AcceptResult(baseline, previous);
        var draft = new XylObjectEditDocument(); draft.AddDefinition(material.Object); draft.ClearHistory();
        draft.SetValue(id, property, "5"); draft.Describe(id, "实验修改");
        Assert.Same(baseline, session.State); Assert.False(session.ResultIsStale);
        session.ApplyObjectCopy(id, draft.Source);
        Assert.Equal(15d, Assert.Single(XylExperimentRunner.Run(session.Plan()).Samples).Outputs!["y"].AsNumber());
        Assert.Same(previous, session.Result); Assert.True(session.ResultIsStale);
        var applied = session.State; session.ApplyObjectCopy(id, draft.Source); Assert.Same(applied, session.State);
        Assert.True(session.History(false)); Assert.Same(baseline, session.State); Assert.False(session.ResultIsStale);
        Assert.True(session.History(true)); Assert.Same(applied, session.State);
        Assert.Equal(before, File.ReadAllText(path)); Assert.Equal(material.AssetId, session.State.Objects.Single().AssetId);
    }
    [Fact]
    public void InvalidCopyIdentityDoesNotChangeExperiment()
    {
        var session = new XylExperimentSession(); var item = new XylExperimentObject(Guid.NewGuid(), "Object", []);
        session.AddObject(Guid.NewGuid(), item); var baseline = session.State;
        var draft = new XylObjectEditDocument(); draft.AddDefinition(item); draft.AddObject();
        Assert.Throws<InvalidOperationException>(() => session.ApplyObjectCopy(item.Id, draft.Source));
        Assert.Same(baseline, session.State);
        draft.RemoveObject(item.Id);
        Assert.Throws<InvalidOperationException>(() => session.ApplyObjectCopy(item.Id, draft.Source));
        Assert.Same(baseline, session.State);
    }
}