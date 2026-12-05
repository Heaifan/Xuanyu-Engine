using Xunit;
using XuanYu.Editor.Xya;

namespace XuanYu.World.Tests;

public sealed class test_XYA02ProjectRecent : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"XYARecent-{Guid.NewGuid():N}");

    [Fact]
    public void DefaultProjectParentIsBesideEngine()
    {
        string engine = Path.Combine(_root, "XuanYuEngine");
        Assert.Equal(_root, ProjectCreationPath.DefaultParent(engine));
        Assert.Equal(Path.Combine(_root, "Game"), ProjectCreationPath.Resolve(
            ProjectCreationPath.DefaultParent(engine), "Game"));
    }

    [Fact]
    public void DetailsPreserveProjectIdentityAndRecentOrder()
    {
        var context = new ProjectContext();
        var a = context.Create(Path.Combine(_root, "A"), "甲"); context.Close();
        var b = context.Create(Path.Combine(_root, "B"), "乙"); context.Close();
        string file = Path.Combine(_root, "editor", "recent.json");
        var recent = new RecentProjects(file);
        recent.Remember(a); recent.Remember(b);
        string resource = Path.Combine(a.RootPath, "test.txt"); File.WriteAllText(resource, "keep");
        var changed = context.EditClosedProject(a.RootPath, "新名称", "测试描述");
        recent.Update(changed);
        var loaded = new RecentProjects(file); loaded.Load();
        Assert.Equal(new[] { "乙", "新名称" }, loaded.Entries.Select(e => e.Name));
        var reopened = context.Open(a.RootPath);
        Assert.Equal(a.Manifest.Id, reopened.Manifest.Id);
        Assert.Equal(a.Manifest.Version, reopened.Manifest.Version);
        Assert.Equal("新名称", reopened.Manifest.Name);
        Assert.Equal("测试描述", reopened.Manifest.Description);
        Assert.Equal(a.RootPath, reopened.RootPath);
        Assert.Equal("keep", File.ReadAllText(resource));
    }

    [Fact]
    public void RemovingRecentLeavesProjectFilesAndPersists()
    {
        var context = new ProjectContext();
        var project = context.Create(Path.Combine(_root, "A"), "甲"); context.Close();
        string file = Path.Combine(_root, "editor", "recent.json");
        var recent = new RecentProjects(file); recent.Remember(project);
        recent.Remove(project.RootPath);
        var loaded = new RecentProjects(file); loaded.Load();
        Assert.Empty(loaded.Entries);
        Assert.True(File.Exists(project.ManifestPath));
        Assert.Equal(project.Manifest, context.Open(project.RootPath).Manifest);
    }

    [Fact]
    public void DeleteRequiresClosedValidProjectAndLeavesOtherProject()
    {
        var context = new ProjectContext();
        var a = context.Create(Path.Combine(_root, "A"), "甲"); context.Close();
        var b = context.Create(Path.Combine(_root, "B"), "乙");
        Assert.Throws<InvalidOperationException>(() => context.DeleteClosedProject(a.RootPath));
        context.Close();
        string invalid = Path.Combine(_root, "invalid"); Directory.CreateDirectory(invalid);
        Assert.Throws<FileNotFoundException>(() => context.DeleteClosedProject(invalid));
        Assert.True(Directory.Exists(invalid));
        File.WriteAllText(Path.Combine(a.RootPath, "resource.txt"), "data");
        context.DeleteClosedProject(a.RootPath);
        Assert.False(Directory.Exists(a.RootPath));
        Assert.True(File.Exists(b.ManifestPath));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}