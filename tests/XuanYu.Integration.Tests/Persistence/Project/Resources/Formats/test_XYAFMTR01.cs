using XuanYu.Core.Xyl;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYAFMTR01
{
    [Theory]
    [InlineData("project.xyproject", "project.xyprj", ProjectResourceKind.ProjectManifest)]
    [InlineData("a.xyscene", "a.xyscn", ProjectResourceKind.Scene)]
    [InlineData("a.xylobj", "a.xyobj", ProjectResourceKind.XylObject)]
    [InlineData("a.xylmodel", "a.xymdl", ProjectResourceKind.XylModel)]
    [InlineData("a.xylcomposite", "a.xycmp", ProjectResourceKind.XylCompositeModel)]
    [InlineData("a.xylexperiment", "a.xyexp", ProjectResourceKind.XylExperiment)]
    [InlineData("a.xyrworkflow", "a.xyrwf", ProjectResourceKind.XyrWorkflow)]
    public void OldAndNewNamesHaveTheSameType(string oldName, string newName, ProjectResourceKind kind)
    {
        Assert.Equal(newName, ProjectFileFormats.CanonicalName(oldName));
        Assert.Equal(kind, ProjectResourceTypes.Classify(oldName, false));
        Assert.Equal(kind, ProjectResourceTypes.Classify(newName, false));
    }

    [Fact]
    public void NewProjectAndFilesUseShortExtensions()
    {
        using var temp = new TestAssetProject(); var wb = new Workbench();
        var project = wb.CreateProject(temp.Root, "Project", r => r.AppendStarterResources(null));
        Assert.Equal("project.xyprj", Path.GetFileName(project.ManifestPath));
        Assert.Equal("Default.xyscn", Path.GetFileName(wb.ActiveScenePath));
        var resources = wb.Project.Resources!;
        string obj = resources.CreateXylObject("Object.xylobj", new(Guid.NewGuid(), "Object", []));
        Assert.Equal("Object.xyobj", Path.GetFileName(obj));
        string model = resources.CreateXylMathModel("Model", XylMathModelJson.Deserialize(
            """{"name":"Model","inputs":{"x":3},"formulas":{"y":"x*2"},"outputs":["y"]}"""));
        Assert.Equal(".xymdl", Path.GetExtension(model));
        string rule = resources.CreateXyrWorkflow("Rule.xyrworkflow", []);
        Assert.Equal("Rule.xyrwf", Path.GetFileName(rule));
        wb.SaveProjectSceneAs(Path.Combine(temp.Root, "World", "Other.xyscene"));
        Assert.Equal("Other.xyscn", Path.GetFileName(wb.ActiveScenePath));
        wb.CloseProject();
    }

    [Fact]
    public void LegacyProjectOpensAndExplicitMigrationKeepsIdentityAndContent()
    {
        using var temp = new TestAssetProject(); var wb = new Workbench();
        var project = wb.CreateProject(temp.Root, "Project", r => r.AppendStarterResources(null));
        var entity = wb.Scene.CreateLogicEntity(); Guid sceneId = wb.ActiveSceneId!.Value;
        string scene = wb.ActiveScenePath!, manifest = project.ManifestPath;
        wb.CloseProject();
        string oldScene = Path.ChangeExtension(scene, ".xyscene");
        string oldManifest = Path.ChangeExtension(manifest, ".xyproject");
        File.Move(scene, oldScene); File.Move(scene + ".asset-id", oldScene + ".asset-id");
        File.Move(manifest, oldManifest);
        Assert.False(RecentProjects.IsMissing(temp.Root));
        wb.OpenProject(temp.Root);
        Assert.Equal(oldScene, wb.ActiveScenePath); Assert.NotNull(wb.World.Find(entity.Id));
        Assert.Equal(sceneId, wb.ActiveSceneId); wb.CloseProject();
        byte[] sceneBytes = File.ReadAllBytes(oldScene), manifestBytes = File.ReadAllBytes(oldManifest);
        Assert.Equal(2, wb.Project.MigrateClosedProject(temp.Root));
        Assert.Equal(sceneBytes, File.ReadAllBytes(scene)); Assert.Equal(manifestBytes, File.ReadAllBytes(manifest));
        Assert.False(File.Exists(oldScene)); Assert.False(File.Exists(oldManifest));
        Assert.Equal(0, wb.Project.MigrateClosedProject(temp.Root));
        wb.OpenProject(temp.Root);
        Assert.Equal(sceneId, wb.ActiveSceneId); Assert.Equal(scene, wb.ActiveScenePath);
        Assert.Equal(project.Manifest.Id, wb.Project.Current!.Manifest.Id); Assert.NotNull(wb.World.Find(entity.Id));
        wb.CloseProject();
    }

    [Fact]
    public void CollisionStopsMigrationBeforeRenamingAnyFile()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "Project"); context.Close();
        string legacy = Path.ChangeExtension(project.ManifestPath, ".xyproject");
        File.Move(project.ManifestPath, legacy);
        string old = Path.Combine(temp.Root, "a.xylobj"), target = Path.Combine(temp.Root, "a.xyobj");
        File.WriteAllText(old, "old"); File.WriteAllText(target, "new");
        Assert.Throws<IOException>(() => context.MigrateClosedProject(temp.Root));
        Assert.Equal("old", File.ReadAllText(old)); Assert.Equal("new", File.ReadAllText(target));
        Assert.True(File.Exists(legacy));
    }
}