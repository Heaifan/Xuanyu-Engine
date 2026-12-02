using Avalonia;
using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Simulation;
using XuanYu.Editor.UI.Top.Terrain;

namespace XuanYu.Editor.UI;

internal static class TopMenuBar
{
    public static Menu Create(Window owner, Workbench wb,
        SceneFileCommands scene, SimulationMenu simulation)
    {
        var reset = new MenuItem { Header = "恢复窗口尺寸" };
        reset.Click += (_, _) =>
        {
            owner.Width = 1280;
            owner.Height = 800;
        };
        var history = new WorkspaceHistoryCommands(owner, wb);
        return new Menu
        {
            Background = EditorTheme.PanelBg,
            Foreground = EditorTheme.TextMain,
            ItemsSource = new MenuItem[]
            {
                new() { Header = "文件", ItemsSource = SceneFileMenu.Create(owner, wb, scene) },
                new() { Header = "编辑", ItemsSource = history.Create() },
                new() { Header = "地图", ItemsSource = TerrainFileMenu.Create(owner, wb) },
                new()
                {
                    Header = "视图",
                    ItemsSource = new MenuItem[]
                    {
                        reset, CreateWorkspaceMenu(wb), GeoOverlayViewMenu.Create(wb),
                        ViewportEnvironmentViewMenu.Create(wb)
                    }
                },
                new() { Header = "运行", ItemsSource = simulation.Create() },
                new() { Header = "帮助", ItemsSource = new[] { CreateAbout(owner) } }
            }
        };
    }

    private static MenuItem CreateWorkspaceMenu(Workbench wb)
    {
        var pages = PageCatalog.All.Select(page =>
        {
            var item = new MenuItem { Header = page.Title };
            item.Click += (_, _) => wb.SwitchTo(page.Id);
            return item;
        }).ToArray();
        return new MenuItem { Header = "工作区", ItemsSource = pages };
    }

    private static MenuItem CreateAbout(Window owner)
    {
        var item = new MenuItem { Header = "关于玄域引擎" };
        item.Click += (_, _) =>
        {
            CenteredEditorDialog dialog = null!;
            var close = EditorDialogChrome.ActionButton("确定", () => dialog.Hide());
            dialog = new CenteredEditorDialog { Title = "关于玄域引擎",
                Content = new StackPanel { Spacing = 10, Children = {
                    new TextBlock { Text = "XuanYu Engine · Editor", FontSize = 16 },
                    new TextBlock { Text = $"UI 程序集版本：{typeof(EditorWindow).Assembly.GetName().Version}\n.NET：{Environment.Version}" } } },
                Footer = EditorDialogChrome.Actions(close) };
            dialog.ShowAt(owner);
        };
        return item;
    }
}