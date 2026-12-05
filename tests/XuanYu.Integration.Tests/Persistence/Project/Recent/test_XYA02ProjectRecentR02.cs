using Xunit;
using XuanYu.Editor.Xya;

namespace XuanYu.World.Tests;

public sealed class test_XYA02ProjectRecentR02 : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"XYARecentR02-{Guid.NewGuid():N}");
    private string RecordPath => Path.Combine(_root, "editor", "recent.json");

    [Fact]
    public void ExternallyDeletedDirectoryIsPrunedAndRemovalPersists()
    {
        var context = new ProjectContext();
        var a = context.Create(Path.Combine(_root, "A"), "甲"); context.Close();
        var b = context.Create(Path.Combine(_root, "B"), "乙"); context.Close();
        var recent = new RecentProjects(RecordPath);
        recent.Remember(b); recent.Remember(a);
        Directory.Delete(a.RootPath, recursive: true);
        var loaded = new RecentProjects(RecordPath); loaded.Load();
        Assert.Equal(1, loaded.PruneMissing());
        Assert.Equal(b.RootPath, Assert.Single(loaded.Entries).RootPath);
        var reopened = new RecentProjects(RecordPath); reopened.Load();
        Assert.Equal(b.RootPath, Assert.Single(reopened.Entries).RootPath);
        Assert.True(File.Exists(b.ManifestPath));
        Assert.Equal(0, reopened.PruneMissing());
    }

    [Fact]
    public void MissingManifestOnlyRemovesRecordNotRemainingFiles()
    {
        var context = new ProjectContext();
        var project = context.Create(Path.Combine(_root, "A"), "甲"); context.Close();
        var recent = new RecentProjects(RecordPath); recent.Remember(project);
        string resource = Path.Combine(project.RootPath, "data.txt");
        File.WriteAllText(resource, "保留"); File.Delete(project.ManifestPath);
        Assert.True(RecentProjects.IsMissing(project.RootPath));
        Assert.Equal(1, recent.PruneMissing());
        Assert.Empty(recent.Entries);
        Assert.Equal("保留", File.ReadAllText(resource));
    }

    [Fact]
    public void CorruptManifestAndValidProjectsAreNotPrunedOrReordered()
    {
        var context = new ProjectContext();
        var a = context.Create(Path.Combine(_root, "A"), "甲"); context.Close();
        var b = context.Create(Path.Combine(_root, "B"), "乙"); context.Close();
        var c = context.Create(Path.Combine(_root, "C"), "丙"); context.Close();
        var recent = new RecentProjects(RecordPath);
        recent.Remember(c); recent.Remember(b); recent.Remember(a);
        File.WriteAllText(a.ManifestPath, "{broken");
        Directory.Delete(b.RootPath, recursive: true);
        Assert.False(RecentProjects.IsMissing(a.RootPath));
        Assert.Equal(1, recent.PruneMissing());
        Assert.Equal(new[] { a.RootPath, c.RootPath }, recent.Entries.Select(entry => entry.RootPath));
        Assert.Throws<InvalidDataException>(() => context.Open(a.RootPath));
        Assert.Null(context.Current);
        Assert.Equal(c.Manifest, context.Open(c.RootPath).Manifest);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}