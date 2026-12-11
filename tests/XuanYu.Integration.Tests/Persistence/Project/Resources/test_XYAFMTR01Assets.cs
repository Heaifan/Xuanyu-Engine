using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAFMTR01Assets
{
    [Fact]
    public void MigrationPreservesRealModelGraphAndExperimentAndWorkflow()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string obj = resources.CreateXylObject("Object", new(Guid.NewGuid(), "Object",
            [new(Guid.NewGuid(), "x", XylValue.FromNumber(4))]));
        string basic = resources.CreateXylModel("Basic", new("计算",
            [new("x", XylValue.FromNumber(3))], [new("y", "x*2")]));
        Guid basicId = resources.ReadIdentity(basic)!.Value, step = Guid.NewGuid();
        string composite = resources.CreateXylCompositeModel("Composite", new("组合",
            [new("x", XylValue.FromNumber(4))],
            [new(step, basicId, "引用", [new("x", new(null, "x"))])], [new("y", new(step, "y"))]));
        var session = new XylExperimentSession(); session.AddObject(resources, obj); session.AddModel(resources, composite);
        string experiment = resources.CreateXylExperiment("Experiment", new(session.State, XylExperimentLayout.Default));
        var draft = new XyrWorkflowDraft(); draft.Insert(XyrWorkflowSlot.Root(0), XyrWorkflowRegistry.CreateDefault().Get("set"));
        string workflow = resources.CreateXyrWorkflow("Workflow", draft.Steps);
        var assets = new[] { (obj, ".xylobj"), (basic, ".xylmodel"), (composite, ".xylcomposite"),
            (experiment, ".xylexperiment"), (workflow, ".xyrworkflow") };
        var snapshots = assets.Select(a => (Path: a.Item1, Old: Path.ChangeExtension(a.Item1, a.Item2),
            Id: resources.ReadIdentity(a.Item1)!.Value, Bytes: File.ReadAllBytes(a.Item1))).ToArray();
        Assert.Equal(new[] { ".xyobj", ".xymdl", ".xycmp", ".xyexp", ".xyrwf" }, assets.Select(a => Path.GetExtension(a.Item1)));
        context.Close();
        foreach (var asset in snapshots)
        {
            File.Move(asset.Path, asset.Old); File.Move(asset.Path + ".asset-id", asset.Old + ".asset-id");
        }
        context.Open(temp.Root); resources = context.Resources!;
        Assert.Equal(8d, resources.LoadXylModel(snapshots[2].Id).Evaluate()["y"].AsNumber());
        Assert.Equal(snapshots[0].Id, resources.OpenXylObject(snapshots[0].Old).AssetId);
        Assert.Equal(snapshots[3].Id, resources.OpenXylExperiment(snapshots[3].Old).AssetId);
        Assert.Equal(snapshots[4].Id, resources.OpenXyrWorkflow(snapshots[4].Old).AssetId);
        context.Close(); Assert.Equal(5, context.MigrateClosedProject(temp.Root));
        context.Open(temp.Root); resources = context.Resources!;
        foreach (var asset in snapshots)
        {
            Assert.False(File.Exists(asset.Old)); Assert.False(File.Exists(asset.Old + ".asset-id"));
            Assert.Equal(asset.Bytes, File.ReadAllBytes(asset.Path));
            Assert.Equal(asset.Id, resources.ReadIdentity(asset.Path));
        }
        Assert.Equal(8d, resources.LoadXylModel(snapshots[2].Id).Evaluate()["y"].AsNumber());
        Assert.Equal(snapshots[3].Id, resources.OpenXylExperiment(experiment).AssetId);
        Assert.Equal(draft.Steps[0].Id, Assert.Single(resources.OpenXyrWorkflow(workflow).Steps).Id);
        context.Close();
    }
}