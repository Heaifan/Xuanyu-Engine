using System.Text.Json;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL02DR03A02
{
    [Fact]
    public void SavedExperimentRestoresIndependentMaterialsAndLayoutAfterSourceDeletion()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        var session = new XylExperimentSession();
        string obj = resources.CreateXylObject("Object", new(Guid.NewGuid(), "Object",
            [new(Guid.NewGuid(), "x", XylValue.FromNumber(4))]));
        string model = resources.CreateXylMathModel("Double", XylMathModelJson.Deserialize(
            """{"name":"Double","inputs":{"x":1},"formulas":{"y":"x*2"},"outputs":["y"]}"""));
        session.AddObject(resources, obj); session.AddModel(resources, model);
        var item = Assert.Single(session.State.Objects).Object;
        session.SetProperty(item.Id, item.Properties[0].Id, XylValue.FromNumber(7));
        var entry = Assert.Single(session.State.Models);
        var layout = new XylExperimentLayout(true, 1, .35, .65,
            [new(false, item.Id, -50, 82), new(true, entry.InstanceId, 600, 140)]);
        string file = resources.CreateXylExperiment("Experiment", new(session.State, layout));
        Guid id = resources.ReadIdentity(file)!.Value;
        Assert.Equal(ProjectResourceKind.XylExperiment, ProjectResourceTypes.Classify(file, false));
        Assert.Equal(file, Assert.Single(resources.XylExperimentFiles()));
        Assert.Equal(id, resources.OpenXylExperiment(file).AssetId);
        resources.DeleteMany([obj, model]);
        var reopened = resources.OpenXylExperiment(file).Asset;
        var restored = new XylExperimentSession(); restored.RestoreConfiguration(reopened.Configuration);
        Assert.Equal(14d, Assert.Single(XylExperimentRunner.Run(restored.Plan()).Samples).Outputs!["y"].AsNumber());
        Assert.Equal(layout.Positions, reopened.Layout.Positions);
        Assert.Equal(layout.GraphRatio, reopened.Layout.GraphRatio);
        Assert.Equal(layout.Mode, reopened.Layout.Mode);
        Assert.True(reopened.Layout.Nodes);
        restored.Configure(90, 3, 100);
        Assert.Equal(file, resources.UpdateXylExperiment(id, new(restored.State, layout)));
        Assert.Equal(id, resources.ReadIdentity(file));
        Assert.Equal(90, resources.OpenXylExperiment(file).Asset.Configuration.Seed);
        string moved = resources.Rename(file, "Renamed.xylexperiment");
        Assert.Equal(id, resources.ReadIdentity(moved));
        Assert.Equal(moved, resources.UpdateXylExperiment(id, new(restored.State, layout)));
        string copy = resources.CreateXylExperiment("Copy", new(restored.State, layout));
        Assert.NotEqual(id, resources.ReadIdentity(copy));
        resources.Delete(moved);
        Assert.Throws<InvalidOperationException>(() => resources.UpdateXylExperiment(id, new(restored.State, layout)));
    }

    [Fact]
    public void DraftCanBeSavedAndMalformedLayoutRejected()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; var session = new XylExperimentSession();
        string path = resources.CreateXylExperiment("Draft", new(session.State, XylExperimentLayout.Default));
        Assert.Empty(resources.OpenXylExperiment(path).Asset.Configuration.Models);
        string source = File.ReadAllText(path);
        File.WriteAllText(path, source.Replace("\"mode\": 0", "\"mode\": 99"));
        Assert.Throws<JsonException>(() => resources.OpenXylExperiment(path));
    }
}
