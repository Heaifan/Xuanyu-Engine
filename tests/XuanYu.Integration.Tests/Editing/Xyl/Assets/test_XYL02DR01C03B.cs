using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR01C03B
{
    [Fact]
    public void MixedPasteIsIndependentAndRestoresHistoryAndRealResults()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var a = new XylExperimentObject(Guid.NewGuid(), "A", [new(Guid.NewGuid(), "value", XylValue.FromNumber(2))]);
        string objectPath = resources.CreateXylObject("A", a), objectBefore = File.ReadAllText(objectPath);
        var definition = XylMathModelJson.Deserialize("""{"name":"Triple","inputs":{"x":3},"formulas":{"y":"3*x"},"outputs":["y"]}""");
        string modelPath = resources.CreateXylMathModel("Triple", definition), modelBefore = File.ReadAllText(modelPath);
        var session = new XylExperimentSession(); session.AddObject(resources, objectPath); session.AddModel(resources, modelPath);
        a = session.State.Objects[0].Object; var original = session.State.Models[0];
        session.ConnectObjectBinding(a.Id, a.Properties[0].Id, original.InstanceId, "x");
        var before = session.State; var result = XylExperimentRunner.Run(session.Plan()); session.AcceptResult(before, result);
        var copied = session.PasteMaterials(session.CopyMaterials([a.Id], [original.InstanceId]));
        var objectId = copied.Objects[a.Id]; var modelId = copied.Models[original.InstanceId];
        var clone = session.State.Objects.Single(o => o.Object.Id == objectId); var model = session.State.Models.Single(m => m.InstanceId == modelId);
        Assert.NotEqual(a.Id, clone.Object.Id); Assert.NotEqual(a.Properties[0].Id, clone.Object.Properties[0].Id);
        Assert.Equal(before.Objects[0].AssetId, clone.AssetId); Assert.Equal(original.AssetId, model.AssetId);
        Assert.NotEqual(original.InstanceId, model.InstanceId);
        Assert.Equal(new XylExperimentInput.Bound(objectId, clone.Object.Properties[0].Id), session.InputsFor(new(objectId, modelId))["x"]);
        Assert.Equal(new XylExperimentInput.Bound(a.Id, a.Properties[0].Id), session.InputsFor(new(a.Id, modelId))["x"]);
        var pasted = session.State;
        Assert.Same(result, session.Result); Assert.True(session.ResultIsStale);
        Assert.True(session.History(false)); Assert.Same(before, session.State); Assert.False(session.ResultIsStale);
        Assert.True(session.History(true)); Assert.Same(pasted, session.State);
        session.EditObjectMaterial(objectId, d => d.SetValue(objectId, clone.Object.Properties[0].Id, "5"));
        var changed = definition with { Formulas = [new("y", "4*x")] };
        session.ReplaceModelMaterial(modelId, resources.CompileXylMathModel(changed, model.AssetId));
        var samples = XylExperimentRunner.Run(session.Plan()).Samples;
        Assert.Equal(4, samples.Count); Assert.All(samples, s => Assert.True(s.Succeeded));
        Assert.Equal(6d, samples.Single(s => s.ObjectId == a.Id && s.ModelId == original.InstanceId).Outputs!["y"].AsNumber());
        Assert.Equal(8d, samples.Single(s => s.ObjectId == a.Id && s.ModelId == modelId).Outputs!["y"].AsNumber());
        Assert.Equal(15d, samples.Single(s => s.ObjectId == objectId && s.ModelId == original.InstanceId).Outputs!["y"].AsNumber());
        Assert.Equal(20d, samples.Single(s => s.ObjectId == objectId && s.ModelId == modelId).Outputs!["y"].AsNumber());
        Assert.Equal(objectBefore, File.ReadAllText(objectPath)); Assert.Equal(modelBefore, File.ReadAllText(modelPath));
        session.RemoveModel(modelId); Assert.Equal(original.InstanceId, Assert.Single(session.State.Models).InstanceId);
    }

    [Fact]
    public void ModelOnlyClipboardCapturesInputsAndSupportsRepeatedPasteWithoutObjects()
    {
        var session = new XylExperimentSession(); Guid id = Guid.NewGuid();
        session.AddModel(new(id, "Triple", XylCompiledModel.Compile(new("Triple", [new("x", XylValue.FromNumber(3))], [new("y", "3*x")]))));
        session.SetInput(new(null, id), "x", new XylExperimentInput.Fixed(XylValue.FromNumber(2)));
        var clipboard = session.CopyMaterials([], [id]);
        session.SetInput(new(null, id), "x", new XylExperimentInput.Fixed(XylValue.FromNumber(5)));
        var first = session.PasteMaterials(clipboard).Models[id]; var second = session.PasteMaterials(clipboard).Models[id];
        Assert.NotEqual(first, second); Assert.Equal(3, session.State.Models.Select(m => m.Name).Distinct().Count());
        Assert.All(session.State.Models, m => Assert.Equal(id, m.AssetId));
        var result = XylExperimentRunner.Run(session.Plan()).Samples;
        Assert.Equal(3, result.Count);
        Assert.Equal(15d, result.Single(s => s.ModelId == id).Outputs!["y"].AsNumber());
        Assert.Equal(6d, result.Single(s => s.ModelId == first).Outputs!["y"].AsNumber());
        Assert.Equal(6d, result.Single(s => s.ModelId == second).Outputs!["y"].AsNumber());
    }

    [Fact]
    public void PasteAfterDeletingSourceDoesNotLeaveDanglingBindings()
    {
        var session = new XylExperimentSession(); Guid id = Guid.NewGuid(), model = Guid.NewGuid(), prop = Guid.NewGuid();
        session.AddObject(Guid.NewGuid(), new(id, "A", [new(prop, "value", XylValue.FromNumber(2))]));
        session.AddModel(new(model, "Triple", XylCompiledModel.Compile(new("Triple", [new("x", XylValue.FromNumber(3))], [new("y", "3*x")]))));
        session.ConnectObjectBinding(id, prop, model, "x");
        var clipboard = session.CopyMaterials([id], [model]);
        session.RemoveMaterials([id], [model]);
        var copies = session.PasteMaterials(clipboard); var obj = Assert.Single(session.State.Objects).Object;
        Assert.Equal(new XylExperimentInput.Bound(obj.Id, obj.Properties[0].Id), session.InputsFor(new(copies.Objects[id], copies.Models[model]))["x"]);
        Assert.Equal(6d, Assert.Single(XylExperimentRunner.Run(session.Plan()).Samples).Outputs!["y"].AsNumber());
    }
}