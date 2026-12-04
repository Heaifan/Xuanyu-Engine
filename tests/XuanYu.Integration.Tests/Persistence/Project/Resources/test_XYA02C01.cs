using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02C01
{
    [Fact]
    public void DirectoryCreationUpdatesRealCatalogAndRejectsInvalidNames()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string folder = resources.CreateDirectory(project.RootPath, "Graphics");
        string nested = resources.CreateDirectory(folder, "Elements");
        Assert.True(Directory.Exists(nested));
        Assert.Equal(3, ProjectCatalog.Read(project).DirectoryCount);
        Assert.Throws<IOException>(() => resources.CreateDirectory(folder, "Elements"));
        Assert.Throws<ArgumentException>(() => resources.CreateDirectory(folder, "../Other"));
        Assert.Throws<ArgumentException>(() => resources.CreateDirectory(folder, ".git"));
        Assert.Throws<ArgumentException>(() => resources.CreateDirectory(Path.GetDirectoryName(temp.Root)!, "Outside"));
    }

    [Fact]
    public void RegistrationAndIdentitySurviveReopenAndProjectMove()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(Path.Combine(temp.Root, "A"), "测试");
        string file = Path.Combine(project.RootPath, "data.json"); File.WriteAllText(file, "{}");
        Assert.Null(context.Resources!.ReadIdentity(file)); Assert.False(File.Exists(file + ".asset-id"));
        Guid id = context.Resources!.Register(file); Assert.NotEqual(Guid.Empty, id);
        Assert.Equal(id, context.Resources!.Register(file)); Assert.Equal("{}", File.ReadAllText(file));
        context.Close(); Assert.Null(context.Resources);
        string moved = Path.Combine(temp.Root, "B"); Directory.Move(project.RootPath, moved);
        var reopened = context.Open(moved); Assert.Equal(project.Manifest.Id, reopened.Manifest.Id);
        Assert.Equal(id, context.Resources!.ReadIdentity(Path.Combine(moved, "data.json"))!.Value);
    }

    [Fact]
    public void ExistingSvgIdentityAndNewRegistrationShareLegacyProtocol()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "测试");
        var legacy = VectorAssetLibrary.ForProject(project.RootPath);
        var doc = new XyvDocument(); doc.AddRectangle(10, 10, 5, 5);
        string first = legacy.Save("First", doc); var old = legacy.GetOrCreateId(first);
        Assert.Equal(old, context.Resources!.Register(first));
        string second = Path.Combine(legacy.DirectoryPath, "Second.svg"); File.Copy(first, second);
        Guid id = context.Resources!.Register(second); Assert.NotEqual(old, id);
        Assert.Equal(id, legacy.GetOrCreateId(second)); Assert.Equal(second, legacy.Find(id));
    }

    [Fact]
    public void MetadataAndOutsideFilesCannotBecomeResources()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(Path.Combine(temp.Root, "Project"), "测试");
        var resources = context.Resources!;
        string outside = Path.Combine(temp.Root, "outside.txt"); File.WriteAllText(outside, "outside");
        Assert.Throws<ArgumentException>(() => resources.Register(outside));
        Assert.Throws<ArgumentException>(() => resources.Register(project.ManifestPath));
        string file = Path.Combine(project.RootPath, "item.txt"); File.WriteAllText(file, "data");
        string meta = file + ".asset-id"; File.WriteAllText(meta, "invalid");
        Assert.Throws<InvalidDataException>(() => resources.Register(file));
        Assert.Equal("invalid", File.ReadAllText(meta));
        Assert.Throws<ArgumentException>(() => resources.Register(meta));
        Assert.False(File.Exists(outside + ".asset-id")); Assert.False(File.Exists(meta + ".asset-id"));
    }

    [Fact]
    public void CatalogTypeClassificationDoesNotChangeFiles()
    {
        using var temp = new TestAssetProject(); var project = new ProjectContext().Create(temp.Root, "测试");
        File.WriteAllText(Path.Combine(temp.Root, "Icon.SVG"), "<svg/>");
        File.WriteAllText(Path.Combine(temp.Root, "data.json"), "{}");
        File.WriteAllText(Path.Combine(temp.Root, "Map.xyscene"), "{}");
        var root = ProjectCatalog.Read(project);
        Assert.Equal(ProjectResourceKind.Directory, root.Kind);
        Assert.Equal(ProjectResourceKind.Vector, root.Children.Single(n => n.Name == "Icon.SVG").Kind);
        Assert.Equal(ProjectResourceKind.Json, root.Children.Single(n => n.Name == "data.json").Kind);
        Assert.Equal(ProjectResourceKind.Scene, root.Children.Single(n => n.Name == "Map.xyscene").Kind);
        Assert.Equal(ProjectResourceKind.ProjectManifest, root.Children.Single(n => n.Name == ProjectContext.ManifestFileName).Kind);
        Assert.Equal(4, root.FileCount); Assert.Empty(Directory.GetFiles(temp.Root, "*.asset-id"));
    }

    [Fact]
    public void SwitchingProjectsUsesNewResourceContext()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var a = context.Create(Path.Combine(temp.Root, "A"), "A"); var first = context.Resources!;
        context.Close(); var b = context.Create(Path.Combine(temp.Root, "B"), "B"); var second = context.Resources!;
        Assert.NotSame(first, second); Assert.Same(b, second.Project);
        second.CreateDirectory(b.RootPath, "OnlyB");
        Assert.False(Directory.Exists(Path.Combine(a.RootPath, "OnlyB")));
        Assert.Throws<ArgumentException>(() => second.CreateDirectory(a.RootPath, "Outside"));
    }
}