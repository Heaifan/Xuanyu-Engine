using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI.Top.Persistence;

internal static class SceneFileMenu
{
    public static object[] Create(Window owner, Workbench wb, SceneFileCommands commands)
    {
        var open = Item("打开场景...", commands.OpenAsync);
        var save = Item("保存场景", commands.SaveAsync);
        var saveAs = Item("场景另存为...", commands.SaveAsAsync);
        var exit = new MenuItem { Header = "退出" }; exit.Click += (_, _) => owner.Close();
        var separator = new Separator();
        if (owner is not EditorWindow editor) return [open, save, saveAs, separator, exit];
        var create = Item("新建项目    Ctrl+N", () => editor.ProjectCommands.NewProjectAsync());
        var load = Item("打开项目    Ctrl+O", () => editor.ProjectCommands.OpenProjectAsync());
        var close = Item("关闭项目    Ctrl+Shift+W", () => editor.ProjectCommands.CloseProjectAsync());
        var folder = Item("打开项目目录", () => editor.ProjectCommands.ShowProjectDirectoryAsync());
        var refresh = Item("刷新资源    F5", () => editor.ProjectCommands.RefreshProjectAsync());
        void Refresh()
        {
            bool project = wb.CurrentId == PageId.Project && !wb.IsSimulating;
            bool active = wb.Project.Current is not null;
            bool toolStartup = wb.CurrentId == PageId.Tools && !active && !wb.IsSimulating;
            create.IsVisible = load.IsVisible = project && !active;
            close.IsVisible = folder.IsVisible = project && active;
            refresh.IsVisible = project || toolStartup;
            refresh.Header = active ? "刷新资源    F5" : "刷新最近项目    F5";
            open.IsVisible = (project || wb.CurrentId == PageId.World) && !wb.IsSimulating;
            save.IsVisible = saveAs.IsVisible = active && wb.CurrentId == PageId.World && !wb.IsSimulating;
            separator.IsVisible = project || toolStartup || wb.CurrentId == PageId.World;
        }
        owner.KeyDown += async (_, e) =>
        {
            if (wb.IsSimulating || e.Source is TextBox || owner.FocusManager?.GetFocusedElement() is TextBox) return;
            bool active = wb.Project.Current is not null;
            if (wb.CurrentId == PageId.World && active)
            {
                if (e.Key == Key.F5 && e.KeyModifiers == KeyModifiers.None)
                { e.Handled = true; await editor.ProjectCommands.RefreshProjectAsync(); return; }
                if (e.Key == Key.S && e.KeyModifiers == KeyModifiers.Control)
                { e.Handled = true; await commands.SaveAsync(); return; }
            }
            if (wb.CurrentId != PageId.Project &&
                !(wb.CurrentId == PageId.Tools && !active && e.Key == Key.F5)) return;
            Func<Task>? action = (e.Key, e.KeyModifiers, active) switch
            {
                (Key.N, KeyModifiers.Control, false) => editor.ProjectCommands.NewProjectAsync,
                (Key.O, KeyModifiers.Control, false) => editor.ProjectCommands.OpenProjectAsync,
                (Key.W, KeyModifiers.Control | KeyModifiers.Shift, true) => editor.ProjectCommands.CloseProjectAsync,
                (Key.F5, KeyModifiers.None, _) => editor.ProjectCommands.RefreshProjectAsync,
                _ => null
            };
            if (action is null) return; e.Handled = true; await action();
        };
        wb.Changed += Refresh; wb.Project.Changed += Refresh; Refresh();
        return [create, load, close, folder, refresh, open, save, saveAs, separator, exit];
    }

    private static MenuItem Item(string label, Func<Task> action)
    {
        var item = new MenuItem { Header = label };
        item.Click += async (_, _) => await action(); return item;
    }
}