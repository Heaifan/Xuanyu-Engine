using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private PageId _recentPage;

    private bool PruneRecent()
    {
        int before = _recent.Entries.Count;
        try
        {
            int removed = _recent.PruneMissing();
            if (removed > 0) _wb.Log.Write($"[XYA/最近项目] 已清理 {removed} 条失效记录。");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        { _wb.Log.Write($"[XYA/最近项目] 清理失败：{error.Message}"); }
        return before != _recent.Entries.Count;
    }

    private void RefreshRecentOnPageChange()
    {
        if (_recentPage == _wb.CurrentId) return;
        _recentPage = _wb.CurrentId;
        if (Context.Current is null && (_recentPage is PageId.Project or PageId.Tools))
            RefreshRecentAvailability();
    }

    private void RefreshRecentAvailability()
    {
        if (PruneRecent()) NotifyRecentChanged();
    }

    private async Task OpenRecentCoreAsync(string path)
    {
        try { await OpenPathAsync(path); }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            if (!RecentProjects.IsMissing(path))
                throw new IOException($"项目暂时无法打开，请检查磁盘或文件：{path}", error);
            ForgetRecent(path);
            throw new IOException($"项目已不存在，已移除最近项目记录：{path}", error);
        }
        catch (UnauthorizedAccessException error)
        { throw new IOException($"无法访问项目，请检查访问权限：{path}", error); }
    }
}