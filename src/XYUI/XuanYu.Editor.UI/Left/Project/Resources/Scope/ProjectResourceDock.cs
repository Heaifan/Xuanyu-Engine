using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Interactivity;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class ProjectResourceDock : Border
{
    private readonly LeftProjectPanel _commands;
    internal LeftProjectPanel Commands => _commands;
    private readonly StackPanel _fileButtons = new() { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
    private readonly ComboBox _range = new() { ItemsSource = new[] { "当前工作区", "全部资源" }, SelectedIndex = 0 };
    private readonly TextBox _search = new();
    private readonly TextBlock _count = WorkspacePanelHeader.CreateLabel("");
    private readonly ResourceBrowserTabs _browserTabs;
    private readonly ScrollViewer _detail = new() { IsVisible = false };
    private readonly string[] _queries = ["", ""];
    private ProjectResourceScope _scope;
    private int _page;
    private bool _runtime, _switching;

    public ProjectResourceDock(LeftProjectPanel commands)
    {
        _commands = commands; Background = EditorTheme.PanelBg;
        Add("新建文件夹", EditorIconPaths.NewFolder, commands.NewFolderAsync);
        Add("新建文件", EditorIconPaths.NewFile, commands.NewResourceAsync);
        Add("导入资源", EditorIconPaths.Import, commands.ImportResourcesAsync);
        Add("刷新资源", EditorIconPaths.Refresh, commands.RefreshProjectAsync);
        _browserTabs = new(["项目", "全局资产库"], SelectLibraryPage);
        _range.HorizontalAlignment = HorizontalAlignment.Stretch;
        _range.SelectionChanged += (_, _) => { if (!_switching) ApplyScope(); };
        commands.RevealAllRequested += () => _range.SelectedIndex = 1;
        commands.ClearSearchRequested += () => _search.Text = "";
        commands.ProjectPageRequested += () => SelectLibraryPage(_scope == ProjectResourceScope.World ? 1 : 0);
        commands.ResourceSelectionChanged += UpdateBrowser;
        _search.TextChanged += (_, _) => { if (!_switching) Search(); };
        BuildGraphicControls();
        var filters = new StackPanel { Spacing = 3, Children = { _range, _graphicControls } };
        _treeScroll = new ScrollViewer { Content = commands, Background = Avalonia.Media.Brushes.Transparent };
        _treeScroll.ContextRequested += commands.OpenBlankResourceMenu;
        _treeScroll.AddHandler(InputElement.PointerPressedEvent, commands.OpenBlankWorldCreateMenu, RoutingStrategies.Tunnel);
        BindLibrary();
        var body = new Grid { Children = { _treeScroll, _libraryScroll, _graphicContent, _detail } };
        var grid = new Grid();
        ResourceBrowserLayout.Compose(grid, _fileButtons, _browserTabs, _search, body, _count, filters);
        Child = grid;
        KeyDown += (_, e) =>
        {
            if (ShortcutBlocked(e) || !MatchesShortcut("edit.search", e)) return;
            e.Handled = true; _search.Focus(); _search.SelectAll();
        };
        ShowPage();
    }

    internal void SetWorkspace(ProjectResourceScope scope, bool runtime = false)
    {
        if (_scope == scope && _runtime == runtime)
        {
            _commands.SetWorldTree(Scene && !_runtime);
            UpdateBrowser();
            return;
        }
        _switching = true;
        _scope = scope; _runtime = runtime;
        _page = 0; _queries[0] = _queries[1] = ""; _range.SelectedIndex = 0;
        _browserTabs[0].Content = scope == ProjectResourceScope.World ? "场景" : "项目";
        _browserTabs[1].Content = scope switch
        {
            ProjectResourceScope.World => "项目",
            ProjectResourceScope.Terrain => "地形",
            ProjectResourceScope.Simulation => "运行实体",
            ProjectResourceScope.Workflow => "XYR 资产库",
            ProjectResourceScope.Graphics => "XYV 资产库",
            _ => "全局资产库"
        };
        ShowPage();
    }

    private void Add(string label, string icon, Func<Task> action) =>
        _fileButtons.Children.Add(ResourceBrowserLayout.Tool(label, icon, () => _ = action()));
}
