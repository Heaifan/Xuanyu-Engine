using Avalonia;
using Avalonia.Layout;
using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Simulation;
using XuanYu.Editor.UI.Top.Shortcuts;

namespace XuanYu.Editor.UI;

internal static class TopMenuBar
{
    public static Menu Create(Window owner, Workbench wb,
        SceneFileCommands scene, SimulationMenu simulation)
    {
        var reset = new MenuItem { Header = "恢复窗口尺寸" };
        reset.Click += (_, _) =>
        {
            owner.WindowState = WindowState.Normal;
            owner.Width = 1280;
            owner.Height = 800;
        };
        var history = new WorkspaceHistoryCommands(owner, wb);
        var settings = new MenuItem { Header = "编辑器设置 · 快捷键..." };
        settings.Click += async (_, _) => await ShortcutSettingsDialog.Show(owner);
        var file = new MenuItem { Header = "文件" };
        file.ItemsSource = SceneFileMenu.Create(owner, wb, scene, file);
        var run = new MenuItem { Header = "运行", ItemsSource = simulation.Create() };
        void RefreshProjectMenus()
        { run.IsEnabled = !wb.RequireProjectForWorkspace || wb.Project.Current is not null; }
        wb.Project.Changed += RefreshProjectMenus; RefreshProjectMenus();
        return new Menu
        {
            Background = EditorTheme.PanelBg,
            Foreground = EditorTheme.TextMain,
            ItemsSource = new MenuItem[]
            {
                file,
                new() { Header = "编辑", ItemsSource = history.Create().Cast<Control>().Concat([new Separator(), settings]).ToArray() },
                new()
                {
                    Header = "视图",
                    ItemsSource = new MenuItem[]
                    {
                        reset, CreateWorkspaceMenu(wb), CreateThemeMenu(), GeoOverlayViewMenu.Create(wb),
                        ViewportEnvironmentViewMenu.Create(wb), TopToolRow.CreateZocMenu(wb)
                    }
                },
                run,
                new() { Header = "帮助", ItemsSource = new[] { CreateAbout(owner) } }
            }
        };
    }

    private static MenuItem CreateThemeMenu()
    {
        var items = Enum.GetValues<EditorThemeMode>().Select(mode =>
        {
            var item = new MenuItem
            {
                Header = mode switch
                {
                    EditorThemeMode.Light => "浅色主题",
                    EditorThemeMode.Dark => "深色主题",
                    _ => "跟随系统"
                },
                ToggleType = MenuItemToggleType.Radio,
                GroupName = "EditorThemeMode",
                IsChecked = EditorThemeManager.Mode == mode,
                Tag = mode
            };
            item.Click += (_, _) => EditorThemeManager.SetMode(mode);
            return item;
        }).ToArray();

        void Refresh()
        {
            foreach (var item in items)
                item.IsChecked = EditorThemeManager.Mode == (EditorThemeMode)item.Tag!;
        }

        EditorThemeManager.ModeChanged += Refresh;
        return new MenuItem { Header = "外观主题", ItemsSource = items };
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
        item.Click += async (_, _) =>
        {
            var dialog = new Window { Title = "关于玄域引擎", Width = 360,
                SizeToContent = SizeToContent.Height, CanResize = false,
                ShowInTaskbar = false, Icon = EditorBrand.CreateWindowIcon(),
                WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var close = new Button { Content = "关闭", HorizontalAlignment = HorizontalAlignment.Right };
            close.Click += (_, _) => dialog.Close();
            var content = new StackPanel { Margin = new Thickness(16), Spacing = 10,
                Children = { EditorBrand.CreateImage(72),
                    new TextBlock { Text = "玄域引擎", FontFamily = EditorFontStyles.Ui,
                        FontSize = EditorFontStyles.Hero,
                        HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock { Text = "XuanYu Engine · Editor", FontFamily = EditorFontStyles.Ui,
                        FontSize = EditorFontStyles.Title,
                        HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock { Text = $"UI 程序集版本：{typeof(EditorWindow).Assembly.GetName().Version}\n.NET：{Environment.Version}" }, close } };
            dialog.Content = EditorDialogChrome.Frame(dialog, content);
            await dialog.ShowDialog(owner);
        };
        return item;
    }
}