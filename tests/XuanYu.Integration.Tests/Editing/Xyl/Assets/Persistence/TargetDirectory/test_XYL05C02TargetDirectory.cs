using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYL05C02TargetDirectory
{
    [Fact]
    public void ObjectUsesBoundDirectoryAndPreservesIdentity()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string folder = resources.CreateDirectory(temp.Root, "Supply");
        resources.SetFolderBinding(folder, FolderSystem.Xyl);
        var item = new XylExperimentObject(Guid.NewGuid(), "Source", []);
        string path = resources.CreateXylObject("Object", item, folder);
        Assert.Equal(Path.Combine(folder, "Object.xyobj"), path);
        var opened = resources.OpenXylObject(path);
        Assert.Equal("Object", opened.Object.Name);
        string original = File.ReadAllText(path);
        Assert.Throws<IOException>(() => resources.CreateXylObject("Object", item, folder));
        Assert.Equal(original, File.ReadAllText(path));
        Assert.Equal(path, resources.UpdateXylObject(opened.AssetId, opened.Object));
        Assert.Equal(opened.AssetId, resources.ReadIdentity(path));
        Assert.Equal(FolderSystem.Xyl, resources.ReadFolderBinding(folder));
    }

    [Fact]
    public void AllModelKindsUseOrdinaryDirectoryAndRemainExecutable()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!;
        string folder = resources.CreateDirectory(temp.Root, "Supply");
        string basic = resources.CreateXylModel("Basic", Basic(), folder);
        var opened = resources.OpenXylModel(basic);
        string composite = resources.CreateXylCompositeModel("Composite", Composite(opened.AssetId), folder);
        string math = resources.CreateXylMathModel("Math", Math(), folder);
        Assert.Equal(Path.Combine(folder, "Basic.xymdl"), basic);
        Assert.Equal(Path.Combine(folder, "Composite.xycmp"), composite);
        Assert.Equal(Path.Combine(folder, "Math.xymdl"), math);
        Assert.Equal(6d, resources.OpenXylModel(composite).Model.Evaluate()["y"].AsNumber());
        var unified = resources.OpenXylModel(math);
        Assert.Equal("Math", Assert.IsType<XylCompiledMathModel>(unified.Model).Definition.Name);
        Assert.Equal(6d, unified.Model.Evaluate()["y"].AsNumber());
        Assert.Equal(math, resources.UpdateXylMathModel(unified.AssetId, Math("x*3")));
        Assert.Equal(9d, resources.LoadXylModel(unified.AssetId).Evaluate()["y"].AsNumber());
        Assert.Null(resources.ReadFolderBinding(folder));
    }

    [Fact]
    public void ExperimentCreatesSingleFileAndRejectsExistingName()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; string folder = resources.CreateDirectory(temp.Root, "Supply");
        var session = new XylExperimentSession(); var asset = new XylExperimentAsset(session.State, XylExperimentLayout.Default);
        string path = resources.CreateXylExperiment("Draft", asset, folder);
        Assert.Equal(Path.Combine(folder, "Draft.xyexp"), path);
        Assert.Empty(Directory.EnumerateDirectories(folder));
        var opened = resources.OpenXylExperiment(path);
        Assert.Throws<IOException>(() => resources.CreateXylExperiment("Draft", asset, folder));
        Assert.Equal(path, resources.UpdateXylExperiment(opened.AssetId, opened.Asset));
        Assert.Equal(opened.AssetId, resources.ReadIdentity(path));
    }

    [Fact]
    public void OmittedParentRetainsAllDefaultLocations()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext(); context.Create(temp.Root, "Project");
        var resources = context.Resources!; string lab = Path.Combine(temp.Root, "Lab");
        string basic = resources.CreateXylModel("Basic", Basic());
        Assert.Equal(Path.Combine(lab, "Models", "Basic.xymdl"), basic);
        Assert.Equal(Path.Combine(lab, "Models", "Composite.xycmp"), resources.CreateXylCompositeModel("Composite", Composite(resources.OpenXylModel(basic).AssetId)));
        Assert.Equal(Path.Combine(lab, "Models", "Math.xymdl"), resources.CreateXylMathModel("Math", Math()));
        Assert.Equal(Path.Combine(lab, "Objects", "Object.xyobj"), resources.CreateXylObject("Object", new(Guid.NewGuid(), "Source", [])));
        var session = new XylExperimentSession();
        Assert.Equal(Path.Combine(lab, "Experiments", "Draft.xyexp"), resources.CreateXylExperiment("Draft", new(session.State, XylExperimentLayout.Default)));
    }

    [Fact]
    public void InvalidParentDoesNotCreateAssetOrFallBack()
    {
        using var temp = new TestAssetProject(); using var outside = new TestAssetProject();
        var context = new ProjectContext(); context.Create(temp.Root, "Project"); var resources = context.Resources!;
        string missing = Path.Combine(temp.Root, "Missing");
        Assert.NotNull(Record.Exception(() => resources.CreateXylObject("Object", new(Guid.NewGuid(), "Source", []), outside.Root)));
        Assert.NotNull(Record.Exception(() => resources.CreateXylMathModel("Math", Math(), missing)));
        Assert.False(Directory.Exists(missing)); Assert.Empty(resources.XylObjectFiles()); Assert.Empty(resources.XylModelFiles());
    }

    private static XylMathModelDefinition Math(string expression = "x*2") => new("Math", [new("x", XylValue.FromNumber(3))], [new("y", expression)], ["y"], new Dictionary<string, Guid>());
    private static XylModelDefinition Basic() => new("Basic", [new("x", XylValue.FromNumber(3))], [new("y", "x*2")]);
    private static XylCompositeDefinition Composite(Guid id)
    {
        Guid step = Guid.NewGuid();
        return new("Composite", [new("x", XylValue.FromNumber(3))], [new(step, id, "Reference", [new("x", new(null, "x"))])], [new("y", new(step, "y"))]);
    }
}