using Xunit;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.World.Tests;

public sealed class test_XYA02A02 : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"XYA02A02-{Guid.NewGuid():N}");

    [Fact]
    public void ProjectContext_ShouldRemainSharedAcrossWorkspaces()
    {
        var wb = new Workbench();
        var project = wb.Project.Create(_root, "测试项目");
        foreach (PageId page in Enum.GetValues<PageId>())
        {
            wb.SwitchTo(page);
            Assert.Same(project, wb.Project.Current);
        }
        wb.Project.Close();
        Assert.Null(wb.Project.Current);
        Assert.Equal(project.Manifest, wb.Project.Open(_root).Manifest);
    }

    [Fact]
    public void OpenMissingProject_ShouldLeaveContextClosedAndAllowRetry()
    {
        var context = new ProjectContext();
        var project = context.Create(Path.Combine(_root, "valid"), "有效项目");
        context.Close();
        string invalid = Path.Combine(_root, "invalid");
        Directory.CreateDirectory(invalid);
        Assert.Throws<FileNotFoundException>(() => context.Open(invalid));
        Assert.Null(context.Current);
        Assert.Equal(project.Manifest, context.Open(project.RootPath).Manifest);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}