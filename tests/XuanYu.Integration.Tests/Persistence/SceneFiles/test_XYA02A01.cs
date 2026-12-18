using Xunit;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.World.Tests;

public sealed class test_XYA02A01 : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"XYA02-{Guid.NewGuid():N}");

    [Fact]
    public void CreateCloseMoveOpen_ShouldPreserveIdentity()
    {
        var context = new ProjectContext();
        string original = Path.Combine(_root, "原项目");
        var created = context.Create(original, "兵无常势");
        Assert.NotEqual(Guid.Empty, created.Manifest.Id);
        Assert.True(File.Exists(created.ManifestPath));
        context.Close();
        Assert.Null(context.Current);
        string moved = Path.Combine(_root, "移动后");
        Directory.Move(original, moved);
        var opened = new ProjectContext().Open(moved);
        Assert.Equal(created.Manifest, opened.Manifest);
        Assert.Equal(moved, opened.RootPath);
    }

    [Fact]
    public void Create_ShouldNotOverwriteNonEmptyDirectory()
    {
        Directory.CreateDirectory(_root);
        string path = Path.Combine(_root, "existing.txt");
        File.WriteAllText(path, "保留");
        var context = new ProjectContext();
        Assert.Throws<IOException>(() => context.Create(_root, "项目"));
        Assert.Equal("保留", File.ReadAllText(path));
        Assert.Null(context.Current);
        Assert.False(File.Exists(Path.Combine(_root, ProjectContext.ManifestFileName)));
    }

    [Fact]
    public void Projects_ShouldHaveDistinctIdentitiesAndSharedContext()
    {
        var wb = new Workbench();
        var context = wb.Project;
        var first = context.Create(Path.Combine(_root, "A"), "同名项目");
        Assert.Same(first, wb.Project.Current);
        Assert.Throws<InvalidOperationException>(() => context.Create(Path.Combine(_root, "B"), "同名项目"));
        context.Close();
        var second = context.Create(Path.Combine(_root, "B"), "同名项目");
        Assert.NotEqual(first.Manifest.Id, second.Manifest.Id);
        Assert.True(File.Exists(first.ManifestPath));
        Assert.True(File.Exists(second.ManifestPath));
    }

    [Theory]
    [InlineData("{invalid")]
    [InlineData("{}")]
    [InlineData("{\"version\":2,\"id\":\"ba2890b4-cf08-44db-ab05-e71508943ddf\",\"name\":\"项目\"}")]
    public void Open_ShouldRejectInvalidManifest(string json)
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Path.Combine(_root, ProjectContext.ManifestFileName), json);
        var context = new ProjectContext();
        Assert.Throws<InvalidDataException>(() => context.Open(_root));
        Assert.Null(context.Current);
    }

    [Fact]
    public void Context_ShouldNotifyOnlySuccessfulStateChanges()
    {
        var context = new ProjectContext();
        int changes = 0;
        context.Changed += () => changes++;
        context.Close();
        Assert.Throws<ArgumentException>(() => context.Create(_root, " "));
        Assert.Equal(0, changes);
        context.Create(_root, "项目");
        Assert.Equal(1, changes);
        context.Close();
        context.Close();
        Assert.Equal(2, changes);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}