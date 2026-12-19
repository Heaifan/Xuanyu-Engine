using System.Text.Json;
using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02FolderUpgrade
{
    [Fact]
    public void LegacyProjectUpgradesOnceAndPreservesChoices()
    {
        using var temp = new TestAssetProject();
        var id = Guid.NewGuid();
        string manifest = Path.Combine(temp.Root, ProjectContext.ManifestFileName);
        File.WriteAllText(manifest, JsonSerializer.Serialize(new { version = 1, id, name = "Legacy" }));
        string graphics = Directory.CreateDirectory(Path.Combine(temp.Root, "Graphics")).FullName;
        string entities = Directory.CreateDirectory(Path.Combine(temp.Root, "Entities")).FullName;
        string simulation = Directory.CreateDirectory(Path.Combine(temp.Root, "Simulation")).FullName;
        File.WriteAllText(Path.Combine(graphics, ".xyfolder"), "{\"system\":\"XYL\"}");
        string asset = Path.Combine(entities, "existing.txt"); File.WriteAllText(asset, "keep");
        var context = new ProjectContext();
        var project = context.Open(temp.Root); var resources = context.Resources!;
        string lab = Path.Combine(temp.Root, "Lab");
        Assert.Equal(id, project.Manifest.Id);
        Assert.True(project.Manifest.DefaultFolderBindingsInitialized);
        Assert.Equal(FolderSystem.Xyl, resources.ReadFolderBinding(graphics));
        Assert.Equal(FolderSystem.Xys, resources.ReadFolderBinding(entities));
        Assert.Equal(FolderSystem.Xyr, resources.ReadFolderBinding(simulation));
        Assert.Equal(FolderSystem.Xyl, resources.ReadFolderBinding(lab));
        Assert.Equal("keep", File.ReadAllText(asset));
        resources.SetFolderBinding(entities, null);
        context.Close(); context.Open(temp.Root);
        Assert.Null(context.Resources!.ReadFolderBinding(entities));
        Assert.Equal(FolderSystem.Xyl, context.Resources.ReadFolderBinding(graphics));
    }
    [Fact]
    public void BareProjectRemainsBareAfterReopen()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "Bare");
        Assert.True(project.Manifest.DefaultFolderBindingsInitialized);
        Assert.Empty(Directory.GetDirectories(temp.Root));
        context.Close(); context.Open(temp.Root);
        Assert.Empty(Directory.GetDirectories(temp.Root));
    }
}