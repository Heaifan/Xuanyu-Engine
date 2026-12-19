using XuanYu.Editor.Xya;
using XuanYu.Editor.Xys;
using XuanYu.Editor.Xyv;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D02BXysStorage
{
    [Fact]
    public void PackageSaveAndRenamePreserveIdentityAndSource()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XysEditDocument();
        string path = resources.CreateEntityPackage("Squad", doc);
        Guid id = resources.ReadIdentity(path)!.Value;
        Assert.Equal(Path.Combine(temp.Root, "Entities", "Squad.json"), path);
        Assert.Equal(path, Assert.Single(resources.EntityPackageFiles()));
        string renamed = resources.Rename(path, "Renamed.json");
        Assert.Equal(renamed, resources.UpdateEntityPackage(id, doc));
        Assert.False(File.Exists(path)); Assert.Equal(id, resources.ReadIdentity(renamed));
        var reopened = new XysEditDocument();
        Assert.Equal(id, resources.OpenEntityPackage(renamed, reopened));
        Assert.Equal(doc.Source, reopened.Source);
        Assert.Throws<IOException>(() => resources.CreateEntityPackage("Renamed.json", doc));
    }

    [Fact]
    public void PackagesAndGraphicsAreIsolatedAcrossProjects()
    {
        using var first = new TestAssetProject(); using var second = new TestAssetProject();
        var context = new ProjectContext(); context.Create(first.Root, "First");
        var resources = context.Resources!; var doc = new XysEditDocument();
        string path = resources.CreateEntityPackage("One", doc); Guid id = resources.ReadIdentity(path)!.Value;
        var shape = new XyvDocument(); shape.AddRectangle(40, 40, 20, 10);
        string graphic = resources.Graphics.SaveTyped("", "Part", shape);
        Guid graphicId = resources.Graphics.GetOrCreateId(graphic);
        context.Close(); context.Create(second.Root, "Second"); resources = context.Resources!;
        Assert.Empty(resources.EntityPackageFiles()); Assert.Null(resources.Graphics.Find(graphicId));
        Assert.Throws<InvalidOperationException>(() => resources.UpdateEntityPackage(id, doc));
        Assert.Throws<ArgumentException>(() => resources.OpenEntityPackage(path, doc));
        Assert.False(Directory.Exists(VectorAssetLibrary.ForProject(second.Root).DirectoryPath));
        context.Close(); context.Open(first.Root);
        Assert.Equal(path, context.Resources!.EntityPackageFiles().Single());
        Assert.Equal(graphic, context.Resources.Graphics.Find(graphicId));
    }

    [Fact]
    public void MovedPackageRetainsIdentityAndDeletedPackageIsNotRecreated()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XysEditDocument(); string path = resources.CreateEntityPackage("One", doc);
        Guid id = resources.ReadIdentity(path)!.Value;
        string folder = resources.CreateDirectory(temp.Root, "Supply");
        string moved = resources.Move(path, folder);
        Assert.False(File.Exists(path)); Assert.True(File.Exists(moved));
        Assert.Equal(id, resources.ReadIdentity(moved));
        Assert.Equal(moved, Assert.Single(resources.EntityPackageFiles()));
        Assert.True(resources.IsEntityPackageFile(moved));
        Assert.Equal(moved, resources.DefaultEntityPackage());
        Assert.Equal(moved, resources.UpdateEntityPackage(id, doc));
        var reopened = new XysEditDocument();
        Assert.Equal(id, resources.OpenEntityPackage(moved, reopened));
        Assert.Equal(doc.Source, reopened.Source);
        resources.Delete(moved);
        Assert.Throws<InvalidOperationException>(() => resources.UpdateEntityPackage(id, doc));
        Assert.False(File.Exists(path)); Assert.False(File.Exists(moved));
        Assert.Empty(resources.EntityPackageFiles());
    }

    [Fact]
    public void XysNavigationIgnoresOrdinaryAndMalformedJson()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!;
        var doc = new XysEditDocument(); string path = resources.CreateEntityPackage("Squad", doc);
        string ordinary = Path.Combine(temp.Root, "Entities", "Test.json");
        string broken = Path.Combine(temp.Root, "Entities", "Broken.json");
        File.WriteAllText(ordinary, "{\"name\":\"Test\",\"value\":100}"); File.WriteAllText(broken, "{");
        Assert.False(resources.IsEntityPackageFile(ordinary)); Assert.False(resources.IsEntityPackageFile(broken));
        Assert.True(resources.IsEntityPackageFile(path)); Assert.Equal(path, Assert.Single(resources.EntityPackageFiles()));
        Assert.Equal(path, resources.DefaultEntityPackage());
        var reopened = new XysEditDocument(); resources.OpenEntityPackage(path, reopened); Assert.Equal(doc.Source, reopened.Source);
        Guid identity = resources.ReadIdentity(path)!.Value; File.WriteAllText(path, "{");
        Assert.Equal(path, resources.UpdateEntityPackage(identity, doc)); Assert.True(resources.IsEntityPackageFile(path));
    }

    [Fact]
    public void DefaultPackageIsExplicitOrUnique()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        context.Create(temp.Root, "Project"); var resources = context.Resources!; var doc = new XysEditDocument();
        Assert.Null(resources.DefaultEntityPackage());
        string a = resources.CreateEntityPackage("A", doc); Assert.Equal(a, resources.DefaultEntityPackage());
        resources.CreateEntityPackage("B", doc); Assert.Null(resources.DefaultEntityPackage());
        string standard = resources.CreateEntityPackage("entities", doc); Assert.Equal(standard, resources.DefaultEntityPackage());
    }
}