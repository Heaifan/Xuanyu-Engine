using Xunit;
using XuanYu.Editor.Pages;

namespace XuanYu.World.Tests;

public sealed class test_Workbench
{
    [Fact]
    public void CatalogAndDefault_KeepFivePagesAndWorldViewport()
    {
        Assert.Equal(new[] { PageId.Project, PageId.World, PageId.Terrain,
            PageId.Simulation, PageId.Tools }, PageCatalog.All.Select(p => p.Id).ToArray());
        var wb = new Workbench();
        Assert.Equal(PageId.World, wb.CurrentId);
        Assert.True(wb.KeepViewportAlive);
        Assert.Single(wb.Log.Items);
    }

    [Fact]
    public void SwitchingPages_UpdatesStateAndNotifiesOnlyOnChange()
    {
        var wb = new Workbench(PageId.Project);
        int notifications = 0;
        wb.Changed += () => notifications++;
        foreach (var page in PageCatalog.All)
        {
            int expected = notifications + (wb.CurrentId == page.Id ? 0 : 1);
            int logs = wb.Log.Items.Count + (wb.CurrentId == page.Id ? 0 : 1);
            wb.SwitchTo(page.Id);
            Assert.Equal(page.Id, wb.CurrentId);
            Assert.Equal(page.Id, wb.Current.Id);
            Assert.True(wb.KeepViewportAlive);
            Assert.Equal(expected, notifications);
            Assert.Equal(logs, wb.Log.Items.Count);
            if (expected > 0) Assert.Contains("切换页面", wb.Log.Items[^1]);
            wb.SwitchTo(page.Id);
            Assert.Equal(expected, notifications);
            Assert.Equal(logs, wb.Log.Items.Count);
        }
    }

    [Fact]
    public void SwitchTo_InvalidPage_ShouldThrow()
    {
        var wb = new Workbench();
        Assert.Throws<ArgumentOutOfRangeException>(() => wb.SwitchTo((PageId)99));
    }
}