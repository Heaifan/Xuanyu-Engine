using XuanYu.Editor.Xya;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02C02Operations
{
    [Fact]
    public void FileCreationRenameAndMoveKeepIdentityAndContents()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string a = resources.CreateDirectory(project.RootPath, "A");
        string b = resources.CreateDirectory(project.RootPath, "B");
        string original = resources.CreateFile(a, "item.json"); var id = resources.ReadIdentity(original);
        Assert.NotNull(id); Assert.Equal("{}", File.ReadAllText(original));
        string renamed = resources.Rename(original, "Renamed.json");
        string moved = resources.Move(renamed, b);
        Assert.False(File.Exists(original)); Assert.False(File.Exists(original + ".asset-id"));
        Assert.False(File.Exists(renamed)); Assert.False(File.Exists(renamed + ".asset-id"));
        Assert.Equal(id, resources.ReadIdentity(moved)); Assert.Equal("{}", File.ReadAllText(moved));
        context.Close(); context.Open(project.RootPath);
        Assert.Equal(id, context.Resources!.ReadIdentity(moved));
    }

    [Fact]
    public void RecursiveCopyGetsNewIdentitiesAndMovePreservesThem()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string folder = resources.CreateDirectory(project.RootPath, "Graphics");
        string child = resources.CreateDirectory(folder, "Elements");
        string item = resources.CreateFile(child, "Circle.svg"); var id = resources.ReadIdentity(item);
        resources.CreateDirectory(child, "Empty");
        string copy = resources.Copy(folder, project.RootPath, "Copy");
        string copied = Path.Combine(copy, "Elements", "Circle.svg"); var newId = resources.ReadIdentity(copied);
        Assert.NotNull(newId); Assert.NotEqual(id, newId);
        Assert.Equal(File.ReadAllText(item), File.ReadAllText(copied));
        Assert.True(Directory.Exists(Path.Combine(copy, "Elements", "Empty")));
        string moved = resources.Rename(copy, "Renamed");
        string next = Path.Combine(moved, "Elements", "Circle.svg");
        Assert.Equal(newId, resources.ReadIdentity(next)); Assert.False(Directory.Exists(copy));
        Assert.Empty(resources.IdentityIssues); resources.RefreshCatalog(); Assert.Empty(resources.IdentityIssues);
        resources.Delete(moved); Assert.False(Directory.Exists(moved)); Assert.True(File.Exists(item));
    }

    [Fact]
    public void FileCopyAndDeleteTreatIdentityAsPartOfResource()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string original = resources.CreateFile(project.RootPath, "data.json"); var id = resources.ReadIdentity(original);
        string copy = resources.Copy(original, project.RootPath, "data-copy.json");
        Assert.NotEqual(id, resources.ReadIdentity(copy));
        resources.Delete(copy); Assert.False(File.Exists(copy)); Assert.False(File.Exists(copy + ".asset-id"));
        Assert.Equal(id, resources.ReadIdentity(original));
    }

    [Fact]
    public void CollisionsAndSelfTransferDoNotOverwriteOrDestroyResources()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(temp.Root, "测试"); var resources = context.Resources!;
        string a = resources.CreateDirectory(project.RootPath, "A"), b = resources.CreateDirectory(a, "B");
        string one = resources.CreateFile(a, "one.json"), two = resources.CreateFile(a, "two.json");
        var id = resources.ReadIdentity(two); File.WriteAllText(two, "{\"keep\":true}");
        Assert.Throws<IOException>(() => resources.Rename(one, "two.json"));
        Assert.Throws<IOException>(() => resources.Copy(one, a, "two.json"));
        Assert.Throws<ArgumentException>(() => resources.Move(a, b));
        Assert.Throws<ArgumentException>(() => resources.Copy(a, b));
        Assert.True(File.Exists(one)); Assert.Equal(id, resources.ReadIdentity(two));
        Assert.Equal("{\"keep\":true}", File.ReadAllText(two));
    }

    [Fact]
    public void ProtectedEntriesAndOutsideDestinationsCannotBeModified()
    {
        using var temp = new TestAssetProject(); var context = new ProjectContext();
        var project = context.Create(Path.Combine(temp.Root, "P"), "测试"); var resources = context.Resources!;
        string path = resources.CreateFile(project.RootPath, "data.json");
        Assert.Throws<ArgumentException>(() => resources.Delete(project.RootPath));
        Assert.Throws<ArgumentException>(() => resources.Delete(project.ManifestPath));
        Assert.Throws<ArgumentException>(() => resources.Delete(path + ".asset-id"));
        Assert.Throws<ArgumentException>(() => resources.Move(path, temp.Root));
        Assert.Throws<ArgumentException>(() => resources.CreateFile(project.RootPath, "bad.xyscene"));
        string folder = resources.CreateDirectory(project.RootPath, "Nested");
        Directory.CreateDirectory(Path.Combine(folder, ".git"));
        Assert.Throws<IOException>(() => resources.Delete(folder));
        Assert.True(File.Exists(path)); Assert.True(File.Exists(project.ManifestPath)); Assert.True(Directory.Exists(folder));
    }
}