using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal event Action? RecentChanged;

    internal void BindRecentMenu(Button button, RecentProject entry)
    {
        var menu = LeftMenuStyle.Create();
        var edit = LeftMenuStyle.Item("编辑项目详情", "✎");
        edit.Click += async (_, _) => await RunAsync(() =>
        {
            EditRecent(entry, button);
            return Task.CompletedTask;
        });
        var remove = LeftMenuStyle.Item("从最近项目移除", "×");
        remove.Click += async (_, _) => await RunAsync(() =>
        {
            ForgetRecent(entry.RootPath);
            return Task.CompletedTask;
        });
        var delete = LeftMenuStyle.Item("删除项目文件…", "×");
        delete.Click += async (_, _) => await RunAsync(() =>
        {
            var project = Context.ReadClosedProject(entry.RootPath);
            ShowPrompt("永久删除项目", $"将永久删除以下项目目录及其中全部文件，无法撤销。\n\n{project.RootPath}",
                null, "永久删除", () =>
                {
                    Context.DeleteClosedProject(project.RootPath);
                    ForgetRecent(project.RootPath);
                    _wb.Log.Write($"[XYA/项目] 已删除目录：{project.RootPath}");
                }, button, dangerous: true);
            return Task.CompletedTask;
        });
        menu.Items.Add(edit); menu.Items.Add(MigrationMenu(entry, button)); menu.Items.Add(remove);
        menu.Items.Add(LeftMenuStyle.Divider()); menu.Items.Add(delete);
        button.ContextMenu = menu;
    }

    private void EditRecent(RecentProject entry, Control anchor)
    {
        var project = Context.ReadClosedProject(entry.RootPath);
        var name = new TextBox { Text = project.Manifest.Name, MinWidth = 300 };
        var description = new TextBox { Text = project.Manifest.Description, AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap, MinHeight = 68 };
        var input = new StackPanel { Spacing = 6, Children = {
            new TextBlock { Text = "项目名称" }, name,
            new TextBlock { Text = "项目描述" }, description,
            new TextBlock { Text = "项目路径（只读）" },
            new TextBox { Text = project.RootPath, IsReadOnly = true, TextWrapping = TextWrapping.Wrap },
            new TextBlock { Text = "项目 GUID（只读）" },
            new TextBox { Text = project.Manifest.Id.ToString("D"), IsReadOnly = true } } };
        ShowPrompt("编辑项目详情", "修改项目名称与描述，不移动目录。", input, "保存", () =>
        {
            var updated = Context.EditClosedProject(project.RootPath, name.Text ?? "", description.Text ?? "");
            _recent.Update(updated);
            NotifyRecentChanged();
            _wb.Log.Write($"[XYA/项目] 已更新详情：{updated.RootPath}");
        }, anchor);
    }

    private void ForgetRecent(string path)
    {
        _recent.Remove(path);
        NotifyRecentChanged();
    }

    private void NotifyRecentChanged()
    {
        ResourceSelectionChanged?.Invoke();
        RecentChanged?.Invoke();
    }
}