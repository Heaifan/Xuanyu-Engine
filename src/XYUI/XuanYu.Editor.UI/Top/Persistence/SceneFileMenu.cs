using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Top.Terrain;
using XuanYu.Editor.UI.Top.Shortcuts;

namespace XuanYu.Editor.UI.Top.Persistence;

internal static class SceneFileMenu
{
    public static object[] Create(Window owner, Workbench wb, SceneFileCommands commands, MenuItem? parent = null)
    {
        var open = Item("打开场景...", commands.OpenAsync);
        var save = Item("保存场景", commands.SaveAsync);
        var saveAs = Item("场景另存为...", commands.SaveAsAsync);
        var exit = new MenuItem { Header = "退出" }; exit.Click += (_, _) => owner.Close();
        var separator = new Separator();
        var terrain = new MenuItem { Header = "地形数据", ItemsSource = TerrainFileMenu.Create(owner, wb) };
        if (owner is not EditorWindow editor) return [open, save, saveAs, terrain, separator, exit];
        var current = Item($"保存当前资产    {ShortcutPreferences.Shared.Get("asset.saveCurrent")}", () => editor.SaveCurrentAssetAsync(commands));
        var all = Item($"保存全部资产    {ShortcutPreferences.Shared.Get("asset.saveAll")}", editor.SaveAllAssetsAsync);
        var create = Item(ShortcutHint("新建项目", "project.new"), () => editor.ProjectCommands.NewProjectAsync());
        var load = Item(ShortcutHint("打开项目", "project.open"), () => editor.ProjectCommands.OpenProjectAsync());
        var close = Item(ShortcutHint("关闭项目", "project.close"), () => editor.ProjectCommands.CloseProjectAsync());
        var folder = Item("打开项目目录", () => editor.ProjectCommands.ShowProjectDirectoryAsync());
        var refresh = Item(ShortcutHint("刷新资源", "resource.refresh"), () => editor.ProjectCommands.RefreshProjectAsync());
        var svg = Item("导入 SVG 为元素…", async () =>
        {
            var panel = editor.ProjectCommands;
            if ((panel.SelectedNode ?? panel.Snapshot) is { } node) await panel.ImportGraphicResourcesAsync(node);
        });
        var recent = new MenuItem { Header = "最近打开" };
        owner.Opened += (_, _) =>
        {
            var panel = editor.ProjectCommands;
            void RefreshRecent() => recent.ItemsSource = panel.Recent.Select(entry =>
                Item(entry.Name, () => panel.OpenRecentAsync(entry.RootPath))).ToArray();
            panel.RecentChanged += RefreshRecent;
            wb.Project.Changed += RefreshRecent; RefreshRecent();
        };
        void Refresh()
        {
            current.Header = $"保存当前资产    {ShortcutPreferences.Shared.Get("asset.saveCurrent")}";
            all.Header = $"保存全部资产    {ShortcutPreferences.Shared.Get("asset.saveAll")}";
            bool project = wb.CurrentId == PageId.Project && !wb.IsSimulating;
            bool active = wb.Project.Current is not null;
            bool toolStartup = wb.CurrentId == PageId.Tools && !active && !wb.IsSimulating;
            create.IsEnabled = load.IsEnabled = recent.IsEnabled = !wb.IsSimulating && !active;
            close.IsEnabled = folder.IsEnabled = !wb.IsSimulating && active;
            svg.IsEnabled = active && !wb.IsSimulating;
            terrain.IsEnabled = !wb.IsSimulating && (!wb.RequireProjectForWorkspace || active);
            refresh.IsVisible = project || toolStartup;
            create.Header = ShortcutHint("新建项目", "project.new"); load.Header = ShortcutHint("打开项目", "project.open");
            close.Header = ShortcutHint("关闭项目", "project.close");
            refresh.Header = ShortcutHint(active ? "刷新资源" : "刷新最近项目", "resource.refresh");
            open.IsVisible = (project || wb.CurrentId == PageId.World) && !wb.IsSimulating;
            save.IsVisible = false;
            saveAs.IsVisible = active && wb.CurrentId == PageId.World && !editor.IsWorldEntityView && !wb.IsSimulating;
            current.IsEnabled = editor.CanSaveCurrentAsset; all.IsEnabled = active && !wb.IsSimulating;
            separator.IsVisible = project || toolStartup || wb.CurrentId == PageId.World;
        }
        owner.KeyDown += async (_, e) =>
        {
            if (ShortcutBlocked(e)) return;
            if (MatchesShortcut("asset.saveCurrent", e) && editor.CanSaveCurrentAsset)
            { e.Handled = true; await editor.SaveCurrentAssetAsync(commands); return; }
            if (wb.IsSimulating) return;
            bool active = wb.Project.Current is not null;
            Func<Task>? action = null;
            if (!active && MatchesShortcut("project.new", e)) action = editor.ProjectCommands.NewProjectAsync;
            else if (!active && MatchesShortcut("project.open", e)) action = editor.ProjectCommands.OpenProjectAsync;
            else if (active && MatchesShortcut("project.close", e)) action = editor.ProjectCommands.CloseProjectAsync;
            else if (MatchesShortcut("resource.refresh", e) &&
                (wb.CurrentId == PageId.Project || wb.CurrentId == PageId.World && active ||
                 wb.CurrentId == PageId.Tools && !active)) action = editor.ProjectCommands.RefreshProjectAsync;
            if (action is null) return; e.Handled = true; await action();
        };
        ShortcutPreferences.Shared.Changed += Refresh;
        owner.Closed += (_, _) => ShortcutPreferences.Shared.Changed -= Refresh; wb.Changed += Refresh; wb.Project.Changed += Refresh; editor.WorldEntityViewChanged += Refresh;
        if (parent is not null) parent.SubmenuOpened += (_, _) => Refresh();
        Refresh();
        return [create, load, recent, close, folder, refresh, open, current, all, saveAs, svg, terrain, separator, exit];
    }

    private static MenuItem Item(string label, Func<Task> action)
    {
        var item = new MenuItem { Header = label };
        item.Click += async (_, _) => await action(); return item;
    }
}