using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Controls.Primitives;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI;

internal sealed partial class XylResourceBrowser : Grid
{
    private readonly ProjectResources _resources;
    private readonly LeftProjectPanel _commands;
    private readonly Action<string> _status;
    private readonly Action _guard;
    private readonly ResourceBrowserTree[] _trees;
    private readonly ResourceBrowserTabs _tabs;
    private readonly TextBox _search = new() { PlaceholderText = "搜索资源名称…" };
    private readonly TextBlock _count = WorkspacePanelHeader.CreateLabel("");
    private readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly string[] _queries = ["", ""];
    private ProjectXylCatalog? _catalog;
    private int _page;
    private bool _active, _switching;

    internal XylResourceBrowser(ProjectResources resources, LeftProjectPanel commands, Action<string> status, Action guard)
    {
        _resources = resources; _commands = commands; _status = status; _guard = guard;
        _trees = [new(Open), new(Open)];
        _tabs = new ResourceBrowserTabs(
            ["项目", "XYL 资产库"], SelectPage);
        for (int i = 0; i < _trees.Length; i++) BindTree(_trees[i], i);
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Micro };
        var create = ResourceBrowserLayout.Tool("新建与导入", EditorIconPaths.Add, ShowCreation);
        tools.Children.Add(create);
        tools.Children.Add(ResourceBrowserLayout.Tool("刷新资源", EditorIconPaths.Refresh, () => _ = commands.RefreshProjectAsync()));
        ResourceBrowserLayout.Compose(this, tools, _tabs, _search, _scroll, _count);
        _scroll.Content = _trees[0];
        _scroll.ContextRequested += BlankMenu;
        _search.TextChanged += (_, _) => { if (!_switching) Render(); };
        KeyDown += (_, e) =>
        {
            if (ShortcutBlocked(e) || !_active || !MatchesShortcut("edit.search", e)) return;
            e.Handled = true; _search.Focus(); _search.SelectAll();
        };
        Paint();
    }

    private static Button Button(string text, Action action)
    {
        var button = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Stretch };
        TopToolRow.StyleButton(button); button.Click += (_, _) => action(); return button;
    }

    private void SelectPage(int page)
    {
        if (_page == page) return;
        var selected = _trees[_page].SelectedTarget;
        _queries[_page] = _search.Text ?? "";
        _page = page; _switching = true;
        try { _search.Text = _queries[page]; } finally { _switching = false; }
        _scroll.Content = _trees[page]; Paint(); Render();
        if (selected is { IsDirectory: false }) _trees[page].SelectFile(selected.Path, true);
    }

    private void Paint()
    {
        _tabs.Select(_page);
    }

    private void Reload()
    {
        try { _catalog = new(_resources); Render(); }
        catch (Exception error) { _status("资源刷新失败：" + error.Message); }
    }
}
