using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using XuanYu.Editor.UI;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class ProjectResourceDock : Border
{
    private readonly LeftProjectPanel _commands;
    internal LeftProjectPanel Commands => _commands;
    private readonly TextBlock _title = WorkspacePanelHeader.CreateLabel("项目资源管理器");
    private readonly StackPanel _tools = new() { Spacing = 3, Margin = new Thickness(4, 2) };
    private readonly StackPanel _fileButtons = new() { Orientation = Orientation.Horizontal, Spacing = 3 };
    private readonly ComboBox _range = new() { ItemsSource = new[] { "当前工作区", "全部资源" }, SelectedIndex = 0 };
    private readonly TextBox _search = new() { PlaceholderText = "搜索资源名称…" };
    private readonly ResourceBrowserTabs _browserTabs;
    private ProjectResourceScope _scope;

    public ProjectResourceDock(LeftProjectPanel commands)
    {
        _commands = commands; Background = EditorTheme.PanelBg;
        Add(_fileButtons, "新建文件夹", "M1 4 H6 L8 6 H15 V14 H1 Z M8 8 V12 M6 10 H10", commands.NewFolderAsync);
        Add(_fileButtons, "新建文件", "M4 1 H10 L14 5 V15 H4 Z M10 1 V5 H14 M9 7 V13 M6 10 H12", commands.NewResourceAsync);
        Add(_fileButtons, "导入资源", "M2 9 V15 H14 V9 M8 1 V11 M4 7 L8 11 12 7", commands.ImportResourcesAsync);
        Add(_fileButtons, "刷新资源", "M13 6 A5 5 0 1 0 13 11 M13 2 V6 H9", commands.RefreshProjectAsync);
        _browserTabs = new ResourceBrowserTabs(["项目库", "资产库"], SelectLibraryPage);
        _browserTabs.Select(0);
        _range.HorizontalAlignment = HorizontalAlignment.Stretch; _range.MinWidth = 144;
        _range.SelectionChanged += (_, _) => ApplyScope(); commands.RevealAllRequested += () => _range.SelectedIndex = 1;
        _search.TextChanged += (_, _) => commands.SetResourceSearch(_search.Text ?? "");
        commands.ClearSearchRequested += () => _search.Text = ""; commands.ResourceSelectionChanged += UpdateSceneCount;
        var headerRow = new Grid { ColumnDefinitions = new("*,Auto"), VerticalAlignment = VerticalAlignment.Center, Children = { _title } };
        Grid.SetColumn(_fileButtons, 1); headerRow.Children.Add(_fileButtons);
        var header = new Border { Background = EditorTheme.PanelHeaderBg, BorderBrush = EditorTheme.Border,
            BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(8, 0, 4, 0), Child = headerRow };
        var filters = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = 4, Children = { _range } };
        Grid.SetColumn(_search, 1); filters.Children.Add(_search); _tools.Children.Add(filters);
        BuildGraphicControls(); _tools.Children.Add(_graphicControls);
        var grid = new Grid { RowDefinitions = new("Auto,Auto,Auto,*"), Children = { header } };
        Grid.SetRow(_tools, 1); grid.Children.Add(_tools); Grid.SetRow(_browserTabs, 2); grid.Children.Add(_browserTabs);
        _treeScroll = new ScrollViewer { Content = commands, Padding = new Thickness(4, 0, 6, 0),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var body = new Grid { Background = EditorTheme.PanelBg, Children = { _treeScroll, _libraryScroll, _graphicContent } };
        body.ContextRequested += commands.OpenBlankResourceMenu;
        body.AddHandler(InputElement.PointerPressedEvent, commands.OpenBlankWorldCreateMenu, RoutingStrategies.Tunnel);
        Grid.SetRow(body, 3); grid.Children.Add(body); Child = grid;
        KeyDown += (_, e) => { if (ShortcutBlocked(e) || !MatchesShortcut("edit.search", e) || !_search.IsVisible || !_tools.IsVisible) return; e.Handled = true; _search.Focus(); };
        RefreshLibrary(_scope);
    }

    internal void SetRuntimeBrowsing(bool runtime) => _fileButtons.IsVisible = !runtime;

    internal void SetWorkspace(ProjectResourceScope scope, string title, bool projectPage)
    {
        bool changed = _scope != scope; _scope = scope;
        if (changed || scope != ProjectResourceScope.World) _title.Text = title;
        _tools.IsVisible = !projectPage; _search.PlaceholderText = scope == ProjectResourceScope.World ? "搜索场景、实体名称…" : "搜索资源名称…";
        if (changed || projectPage) _search.Text = ""; if (changed) _range.SelectedIndex = 0;
        ApplyScope(); RefreshLibrary(scope); if (changed) UpdateSceneCount();
    }

    private void UpdateSceneCount() { if (_scope == ProjectResourceScope.World) _title.Text = $"世界资源浏览器 · 场景 {_commands.Snapshot?.Descendants().Count(n => n.Kind == ProjectResourceKind.Scene) ?? 0}"; }
    private void ApplyScope() => _commands.SetScope(_range.SelectedIndex == 1 ? ProjectResourceScope.All : _scope);
    private void Add(Panel row, string label, string icon, Func<Task> action) { var button = ResourceBrowserLayout.Tool(label, icon, () => _ = action()); button.Width = 28; row.Children.Add(button); }
}