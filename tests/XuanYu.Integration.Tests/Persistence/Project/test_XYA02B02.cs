using Xunit;
using XuanYu.Editor.Xya;

namespace XuanYu.World.Tests;

public sealed class test_XYA02B02 : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"XYA02B02-{Guid.NewGuid():N}");

    [Fact]
    public void CatalogReadsActualHierarchyAndSizes()
    {
        var project = new ProjectContext().Create(_root, "真实项目");
        string folder = Path.Combine(_root, "World", "Nested");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "test.bin"), [1, 2, 3]);
        Directory.CreateDirectory(Path.Combine(_root, "Empty"));
        var root = ProjectCatalog.Read(project);
        Assert.Equal("真实项目", root.Name);
        Assert.Equal(2, root.FileCount);
        Assert.Equal(4, root.DirectoryCount);
        Assert.Equal(new FileInfo(project.ManifestPath).Length + 3, root.Bytes);
        var world = Assert.Single(root.Children, child => child.Name == "World");
        var nested = Assert.Single(world.Children);
        Assert.Equal("Nested", nested.Name);
        Assert.Equal(3, Assert.Single(nested.Children).Bytes);
        Assert.Empty(Assert.Single(root.Children, child => child.Name == "Empty").Children);
    }

    [Fact]
    public void RefreshReflectsChangesWithoutCreatingFiles()
    {
        var project = new ProjectContext().Create(_root, "项目");
        var original = ProjectCatalog.Read(project);
        string path = Path.Combine(_root, "data.json"); File.WriteAllText(path, "{}");
        var updated = ProjectCatalog.Read(project);
        Assert.Equal(1, original.FileCount); Assert.Equal(2, updated.FileCount);
        File.Delete(path);
        Assert.Equal(1, ProjectCatalog.Read(project).FileCount);
        Assert.Equal(new[] { project.ManifestPath }, Directory.GetFiles(_root));
    }

    [Fact]
    public void GitMetadataAndAssetIdentityAreHiddenButIdentityBytesAreCounted()
    {
        var project = new ProjectContext().Create(_root, "项目");
        string git = Path.Combine(_root, ".git"); Directory.CreateDirectory(git);
        File.WriteAllText(Path.Combine(git, "HEAD"), "metadata");
        File.WriteAllText(Path.Combine(_root, "Icon.svg.asset-id"), Guid.NewGuid().ToString());
        var root = ProjectCatalog.Read(project);
        Assert.Equal(1, root.FileCount);
        Assert.DoesNotContain(root.Descendants(), child => child.Name == ".git");
        Assert.DoesNotContain(root.Children, child => child.Name == "Icon.svg.asset-id");
        Assert.Equal(new FileInfo(project.ManifestPath).Length + 36, root.Bytes);
    }

    [Fact]
    public void DifferentProjectsHaveDifferentSnapshots()
    {
        var context = new ProjectContext();
        var first = context.Create(Path.Combine(_root, "A"), "甲"); context.Close();
        var second = context.Create(Path.Combine(_root, "B"), "乙");
        File.WriteAllText(Path.Combine(first.RootPath, "only-a.txt"), "A");
        Assert.Equal(2, ProjectCatalog.Read(first).FileCount);
        Assert.Equal(1, ProjectCatalog.Read(second).FileCount);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }
}