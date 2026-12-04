using XuanYu.Editor.Pages;
using Xunit;

namespace XuanYu.World.Tests;

public sealed class test_XYA02D01SharedProject
{
    [Fact]
    public void FiveWorkspacesUseOneProjectResourceContext()
    {
        using var oldLibrary = new TestAssetProject();
        using var first = new TestAssetProject();
        using var second = new TestAssetProject();
        var wb = new Workbench(managedAssetProjectRoot: oldLibrary.Root);
        var project = wb.Project.Create(first.Root, "共享项目");
        var resources = wb.Project.Resources!;
        wb.SwitchTo(PageId.World);
        string folder = resources.CreateDirectory(first.Root, "Shared");
        wb.SwitchTo(PageId.Tools);
        string path = wb.Project.Resources!.CreateFile(folder, "Probe.json");
        Guid id = resources.ReadIdentity(path)!.Value;
        foreach (PageId page in Enum.GetValues<PageId>())
        {
            wb.SwitchTo(page);
            Assert.Same(project, wb.Project.Current);
            Assert.Same(resources, wb.Project.Resources);
            Assert.Equal(id, wb.Project.Resources!.ReadIdentity(path));
            Assert.Contains(wb.Project.Resources!.RefreshCatalog().Descendants(), node => node.Path == path);
        }
        wb.SwitchTo(PageId.Simulation);
        string moved = resources.Rename(path, "Renamed.json");
        wb.SwitchTo(PageId.Project);
        Assert.Equal(id, wb.Project.Resources!.ReadIdentity(moved));
        wb.Project.Close(); Assert.Null(wb.Project.Resources);
        wb.Project.Create(second.Root, "其他项目");
        Assert.NotSame(resources, wb.Project.Resources);
        Assert.DoesNotContain(wb.Project.Resources!.RefreshCatalog().Descendants(), node => node.Path == moved);
        wb.Project.Close(); wb.Project.Open(first.Root);
        Assert.Equal(id, wb.Project.Resources!.ReadIdentity(moved));
    }
}