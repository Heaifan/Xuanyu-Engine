using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL05C02StarterAssets
{
    [Fact]
    public void ObjectStarterCanBeOpenedAndSavedInPlace()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; string folder = resources.CreateDirectory(temp.Root, "Supply");
        resources.SetFolderBinding(folder, FolderSystem.Xyl);
        string path = resources.CreateXylStarterAsset(folder, "Object", ProjectResourceKind.XylObject);
        Assert.Equal(Path.Combine(folder, "Object.xyobj"), path);
        var opened = resources.OpenXylObject(path);
        Assert.NotEqual(Guid.Empty, opened.Object.Id);
        Assert.Equal("Object", opened.Object.Name); Assert.Empty(opened.Object.Properties);
        Assert.Throws<IOException>(() => resources.CreateXylStarterAsset(folder, "Object", ProjectResourceKind.XylObject));
        var doc = new XylObjectEditDocument(); var assets = new XylObjectAssets(resources, doc);
        Guid id = assets.Open(path); Guid property = doc.AddProperty(id);
        doc.SetValue(id, property, "7");
        Assert.Equal(path, assets.Save(id));
        Assert.Equal(opened.AssetId, resources.ReadIdentity(path));
        Assert.Equal(7d, Assert.Single(resources.OpenXylObject(path).Object.Properties).Value.AsNumber());
    }

    [Fact]
    public void MathStarterExecutesAndSessionSaveKeepsIdentity()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; string parent = resources.CreateDirectory(temp.Root, "Supply");
        resources.SetFolderBinding(parent, FolderSystem.Xyl);
        string folder = resources.CreateDirectory(parent, "Child");
        Assert.Equal(FolderSystem.Xyl, resources.ResolveFolderBinding(folder));
        string path = resources.CreateXylStarterAsset(folder, "Math", ProjectResourceKind.XylModel);
        Assert.Equal(Path.Combine(folder, "Math.xymdl"), path);
        var opened = resources.OpenXylModel(path);
        var model = Assert.IsType<XylCompiledMathModel>(opened.Model);
        Assert.Equal("Math", model.Definition.Name); Assert.Equal(0d, model.Evaluate()["y"].AsNumber());
        var session = new XylMathEditSession(); session.Open(opened.AssetId, model);
        session.ApplyDefinition(session.Definition with { Formulas = [new("y", "7")] });
        Assert.Equal(path, session.Save(resources));
        Assert.Equal(opened.AssetId, resources.ReadIdentity(path));
        Assert.Equal(7d, resources.LoadXylModel(opened.AssetId).Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void LegacyCompositeIsRejectedByProfessionalStarter()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; string folder = resources.CreateDirectory(temp.Root, "Supply");
        var entries = Directory.GetFileSystemEntries(folder).OrderBy(p => p).ToArray();
        Assert.Throws<ArgumentException>(() => resources.CreateXylStarterAsset(folder, "Composite", ProjectResourceKind.XylCompositeModel));
        Assert.Empty(resources.XylModelFiles());
        Assert.Equal(entries, Directory.GetFileSystemEntries(folder).OrderBy(p => p).ToArray());
    }

    [Fact]
    public void LegacyCompositeCanBeOpenedAndSavedInPlace()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; string folder = resources.CreateDirectory(temp.Root, "Supply");
        var draft = new XylCompositeEditSession();
        Guid inline = draft.AddFormula(resources, "初始公式", new("y", "0"));
        draft.SetOutput(resources, new("y", new(inline, "y")));
        string path = resources.CreateXylCompositeModel("Composite", draft.Definition with { Name = "Composite" }, folder);
        Assert.Equal(Path.Combine(folder, "Composite.xycmp"), path);
        var session = new XylCompositeEditSession(); session.Open(resources, path);
        Assert.Equal("Composite", session.Definition.Name);
        var step = Assert.Single(session.Definition.Steps); Assert.NotNull(step.InlineFormula);
        Assert.Equal(0d, session.Evaluate(resources).Values["y"].AsNumber());
        Assert.Single(resources.XylModelFiles());
        Assert.DoesNotContain(resources.InspectReferences().References, r => r.SourcePath == path);
        Guid id = session.AssetId!.Value;
        session.SetFormula(resources, step.Id, new("y", "7"));
        Assert.Equal(path, session.Save(resources)); Assert.Equal(id, resources.ReadIdentity(path));
        Assert.Equal(7d, resources.LoadXylModel(id).Evaluate()["y"].AsNumber());
    }

    [Fact]
    public void ExperimentStarterCreatesSingleFileAndCanBeUpdated()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; string folder = resources.CreateDirectory(temp.Root, "Supply");
        string path = resources.CreateXylStarterAsset(folder, "Draft", ProjectResourceKind.XylExperiment);
        Assert.Equal(Path.Combine(folder, "Draft.xyexp"), path);
        Assert.Empty(Directory.EnumerateDirectories(folder));
        var opened = resources.OpenXylExperiment(path);
        Assert.Empty(opened.Asset.Configuration.Objects); Assert.Empty(opened.Asset.Configuration.Models);
        Assert.Null(opened.Asset.Result);
        Assert.Throws<IOException>(() => resources.CreateXylStarterAsset(folder, "Draft", ProjectResourceKind.XylExperiment));
        var update = opened.Asset with { Configuration = opened.Asset.Configuration with { Seed = 90 } };
        Assert.Equal(path, resources.UpdateXylExperiment(opened.AssetId, update));
        Assert.Equal(opened.AssetId, resources.ReadIdentity(path));
        Assert.Equal(90, resources.OpenXylExperiment(path).Asset.Configuration.Seed);
    }
}