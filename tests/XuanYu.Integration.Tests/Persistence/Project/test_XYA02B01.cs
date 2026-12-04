using Xunit;
using XuanYu.Editor.Xya;

namespace XuanYu.World.Tests;

public sealed class test_XYA02B01 : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"XYA02B01-{Guid.NewGuid():N}");

    [Fact]
    public void ProjectCreationPath_ShouldMatchCreatedDirectory()
    {
        string path = ProjectCreationPath.Resolve(_root, "测试项目");
        var context = new ProjectContext();
        var project = context.Create(path, "测试项目");
        Assert.Equal(Path.Combine(_root, "测试项目"), project.RootPath);
        Assert.True(File.Exists(project.ManifestPath));
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("  ")]
    public void InvalidName_ShouldNotResolve(string name) =>
        Assert.Throws<ArgumentException>(() => ProjectCreationPath.Resolve(_root, name));

    [Fact]
    public void RecentProjects_ShouldPersistAndReorderAcrossInstances()
    {
        var context = new ProjectContext();
        var a = context.Create(Path.Combine(_root, "A"), "甲"); context.Close();
        var b = context.Create(Path.Combine(_root, "B"), "乙"); context.Close();
        string file = Path.Combine(_root, "editor", "recent.json");
        var first = new RecentProjects(file);
        first.Remember(a); first.Remember(b); first.Remember(a);
        var second = new RecentProjects(file); second.Load();
        Assert.Equal(new[] { a.RootPath, b.RootPath }, second.Entries.Select(e => e.RootPath));
        Assert.Equal(new[] { "甲", "乙" }, second.Entries.Select(e => e.Name));
        var reopened = context.Open(second.Entries[0].RootPath);
        Assert.Equal(a.Manifest, reopened.Manifest);
    }

    [Fact]
    public void RecentProjects_ShouldRejectMalformedData()
    {
        Directory.CreateDirectory(_root);
        string file = Path.Combine(_root, "recent.json");
        File.WriteAllText(file, "[{\"Name\":\"A\",\"RootPath\":\"relative\"}]");
        var recent = new RecentProjects(file);
        Assert.Throws<InvalidDataException>(recent.Load);
        Assert.Empty(recent.Entries);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}