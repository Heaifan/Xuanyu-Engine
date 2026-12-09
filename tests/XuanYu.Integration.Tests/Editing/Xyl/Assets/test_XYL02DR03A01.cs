using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed partial class test_XYL02DR03A01
{
    [Fact]
    public void ConfigurationRestoresCompiledDependenciesAndIndependentCopies()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string basicPath = resources.CreateXylModel("Basic", Basic(2));
        Guid basicId = resources.ReadIdentity(basicPath)!.Value;
        Guid step = Guid.NewGuid();
        string compositePath = resources.CreateXylCompositeModel("Legacy", new("Legacy", [new("x", XylValue.FromNumber(1))],
            [new(step, basicId, "Basic", [new("x", new(null, "x"))])], [new("y", new(step, "y"))]));
        Guid compositeId = resources.ReadIdentity(compositePath)!.Value;
        string modelPath = resources.CreateXylMathModel("Root", Root(compositeId, 1));
        var property = new XylExperimentProperty(Guid.NewGuid(), "k", XylValue.FromNumber(2));
        string objectPath = resources.CreateXylObject("甲", new(Guid.NewGuid(), "甲", [property]));
        string originalModel = File.ReadAllText(modelPath), originalObject = File.ReadAllText(objectPath);
        var session = new XylExperimentSession(); session.AddObject(resources, objectPath); session.AddModel(resources, modelPath);
        var obj = Assert.Single(session.State.Objects).Object;
        var model = Assert.Single(session.State.Models);
        session.SetProperty(obj.Id, obj.Properties[0].Id, XylValue.FromNumber(7));
        session.ReplaceModelMaterial(model.InstanceId, resources.CompileXylMathModel(Root(compositeId, 3), model.AssetId));
        session.SetInput(new(obj.Id, model.InstanceId), "x", new XylExperimentInput.Bound(obj.Id, obj.Properties[0].Id));
        var pasted = session.PasteMaterials(session.CopyMaterials([], [model.InstanceId]));
        Guid copyId = pasted.Models[model.InstanceId];
        session.SetInput(new(obj.Id, copyId), "x", new XylExperimentInput.Fixed(XylValue.FromNumber(5)));
        session.Configure(42, 2, 100);
        string snapshot = XylExperimentConfigurationJson.Serialize(session.State);
        Assert.Equal(originalModel, File.ReadAllText(modelPath));
        Assert.Equal(originalObject, File.ReadAllText(objectPath));
        resources.UpdateXylModel(basicId, Basic(100));
        context.Close();
        var restored = new XylExperimentSession(); restored.RestoreConfiguration(snapshot);
        Assert.Equal(snapshot, XylExperimentConfigurationJson.Serialize(restored.State));
        Assert.Equal(new[] { model.InstanceId, copyId }, restored.State.Models.Select(item => item.InstanceId));
        Assert.All(restored.State.Models, item => Assert.Equal(model.AssetId, item.AssetId));
        Assert.Equal(7d, Assert.Single(restored.State.Objects).Object.Properties[0].Value.AsNumber());
        var result = XylExperimentRunner.Run(restored.Plan());
        Assert.Equal(4, result.Samples.Count);
        Assert.All(result.Samples, sample => Assert.Equal(sample.ModelId == copyId ? 13d : 17d, sample.Outputs!["y"].AsNumber()));
        Assert.False(restored.History(false));
        Assert.Null(restored.Result);
    }

    private static XylModelDefinition Basic(int factor) => new("Basic", [new("x", XylValue.FromNumber(1))],
        [new("y", $"x*{factor}")]);

    private static XylMathModelDefinition Root(Guid compositeId, int offset) => XylMathModelJson.Deserialize($$$"""
        {"name":"Root","inputs":{"x":1},"formulas":{"y":"Legacy(x)+{{{offset}}}"},"outputs":["y"],"references":{"Legacy":"{{{compositeId:D}}}"}}
        """);
}