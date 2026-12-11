using Avalonia.Controls;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private MenuItem MigrationMenu(RecentProject entry, Control anchor)
    {
        var item = LeftMenuStyle.Item("迁移至新版文件后缀…", "↻");
        item.Click += async (_, _) => await RunAsync(() =>
        {
            var project = Context.ReadClosedProject(entry.RootPath);
            ShowPrompt("迁移文件后缀", $"仅重命名旧版玄域文件及对应身份文件，不修改内容或 GUID。请先备份工程。\n\n{project.RootPath}",
                null, "迁移", () =>
                {
                    int count = Context.MigrateClosedProject(project.RootPath);
                    _wb.Log.Write($"[XYA/文件后缀] 已迁移 {count} 个文件：{project.RootPath}");
                    NotifyRecentChanged();
                }, anchor);
            return Task.CompletedTask;
        });
        return item;
    }
}