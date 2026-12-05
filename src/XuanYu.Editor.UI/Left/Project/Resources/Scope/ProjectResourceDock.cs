using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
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
    private ProjectResourceScope _scope;
    private readonly TextBox _search = new() { PlaceholderText = "搜索资源名称…" };

    public ProjectResourceDock(LeftProjectPanel commands)
    {
        _commands = commands;
        Background = EditorTheme.PanelBg;
        Add(_fileButtons, "新建文件夹", "M1 4 H6 L8 6 H15 V14 H1 Z M8 8 V12 M6 10 H10", commands.NewFolderAsync);
        Add(_fileButtons, "新建文件", "M4 1 H10 L14 5 V15 H4 Z M10 1 V5 H14 M9 7 V13 M6 10 H12", commands.NewResourceAsync);
        Add(_fileButtons, "导入资源", "M2 9 V15 H14 V9 M8 1 V11 M4 7 L8 11 12 7", commands.ImportResourcesAsync);
        Add(_fileButtons, "刷新资源", "M13 6 A5 5 0 1 0 13 11 M13 2 V6 H9", commands.RefreshProjectAsync);
        _range.HorizontalAlignment = HorizontalAlignment.Stretch;
        _range.SelectionChanged += (_, _) => ApplyScope();
        commands.RevealAllRequested += () => _range.SelectedIndex = 1;
        _search.TextChanged += (_, _) => commands.SetResourceSearch(_search.Text ?? "");
        commands.ClearSearchRequested += () => _search.Text = "";
        commands.ResourceSelectionChanged += UpdateSceneCount;
        _tools.Children.Add(_fileButtons); _tools.Children.Add(_range); _tools.Children.Add(_search);
        BuildGraphicControls(); _tools.Children.Add(_graphicControls);
        var grid = new Grid { RowDefinitions = new("Auto,Auto,*") };
        grid.Children.Add(WorkspacePanelHeader.Create(_title));
        Grid.SetRow(_tools, 1); grid.Children.Add(_tools);
        _treeScroll = new ScrollViewer { Content = commands, Padding = new Thickness(4, 0, 6, 0),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var body = new Grid { Background = EditorTheme.PanelBg, Children = { _treeScroll, _graphicContent } };
        body.ContextRequested += commands.OpenBlankResourceMenu;
        body.AddHandler(InputElement.PointerPressedEvent, commands.OpenBlankWorldCreateMenu, RoutingStrategies.Tunnel);
        Grid.SetRow(body, 2); grid.Children.Add(body); Child = grid;
    }

    internal void SetRuntimeBrowsing(bool runtime) => _fileButtons.IsVisible = !runtime;

    internal void SetWorkspace(ProjectResourceScope scope, string title, bool projectPage)
    {
        bool changed = _scope != scope;
        _scope = scope; if (changed || scope != ProjectResourceScope.World) _title.Text = title; _tools.IsVisible = !projectPage;
        _search.PlaceholderText = scope == ProjectResourceScope.World ? "搜索场景、实体名称…" : "搜索资源名称…";
        if (changed || projectPage) _search.Text = "";
        if (changed) _range.SelectedIndex = 0;
        ApplyScope(); if (changed) UpdateSceneCount();
    }

    private void UpdateSceneCount()
    {
        if (_scope == ProjectResourceScope.World)
            _title.Text = $"世界资源浏览器 · 场景 {_commands.Snapshot?.Descendants().Count(n => n.Kind == ProjectResourceKind.Scene) ?? 0}";
    }

    private void ApplyScope() => _commands.SetScope(_range.SelectedIndex == 1 ? ProjectResourceScope.All : _scope);

    private static void Add(Panel row, string label, string icon, Func<Task> action)
    {
        var button = new Button(); EditorToolStyles.Configure(button, label, icon);
        button.Width = 28; button.Padding = new Thickness(0);
        ((StackPanel)button.Content!).Children[1].IsVisible = false;
        button.Click += async (_, _) => await action(); row.Children.Add(button);
    }
}