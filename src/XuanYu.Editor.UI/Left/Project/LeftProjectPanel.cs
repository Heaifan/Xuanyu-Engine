using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel : StackPanel
{
    private readonly Workbench _wb;
    private ProjectContext Context => _wb.Project;
    private readonly TreeView _projectTree = new() { SelectionMode = SelectionMode.Multiple };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
    private readonly RecentProjects _recent = new(RecentProjects.DefaultPath);
    internal IReadOnlyList<RecentProject> Recent => _recent.Entries;

    public LeftProjectPanel(Workbench wb)
    {
        _wb = wb;
        Spacing = 4;
        Margin = new Thickness(0, 4, 0, 4);
        _projectTree.SelectionChanged += (_, _) => OnTreeSelection();
        _projectTree.ContextMenu = BuildResourceMenu();
        _projectTree.KeyDown += ResourceKeyDown;
        _projectTree.AddHandler(InputElement.PointerMovedEvent, ResourcePointerMoved, RoutingStrategies.Bubble, true);
        _projectTree.AddHandler(InputElement.PointerReleasedEvent, (_, _) =>
        { _dragPress = null; if (_dragToken is null) _dragNode = null; }, RoutingStrategies.Tunnel, true);
        ScrollViewer.SetHorizontalScrollBarVisibility(_projectTree, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(_projectTree, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        Children.Add(_projectTree);
        Children.Add(_status);
        try { _recent.Load(); }
        catch (Exception error) { _wb.Log.Write($"[XYA/最近项目] 读取失败：{error.Message}"); }
        Context.Changed += RefreshProject;
        RefreshProject();
    }

    internal Task NewProjectAsync() => RunAsync(CreateAsync);
    internal Task OpenProjectAsync() => RunAsync(OpenAsync);
    internal Task OpenRecentAsync(string path) => RunAsync(() => OpenPathAsync(path));

    internal Task CloseProjectAsync() => RunAsync(CloseAsync);
    internal Task ShowProjectDirectoryAsync() => RunAsync(OpenDirectoryAsync);
    internal Task RefreshProjectAsync() => RunAsync(RefreshResourcesAsync);

    private static MenuItem ProjectMenuItem(string label, Func<Task> action)
    {
        var item = new MenuItem { Header = label };
        item.Click += async (_, _) => await action();
        return item;
    }

    private async Task RunAsync(Func<Task> action)
    {
        try
        {
            if (_wb.IsSimulating) throw new InvalidOperationException("请先停止模拟。");
            _status.Text = "";
            await action();
        }
        catch (Exception error)
        {
            _status.Text = error.Message;
            _wb.Log.Write($"[XYA/项目] 操作失败：{error.Message}");
        }
    }

    private void RefreshProject()
    {
        ClearResourceClipboard();
        var project = Context.Current;
        _projectTree.IsVisible = project is not null;
        _status.Text = project is null ? "尚未打开项目" : "";
        if (project is not null)
        {
            try { _recent.Remember(project); }
            catch (Exception error) { _wb.Log.Write($"[XYA/最近项目] 保存失败：{error.Message}"); }
            ShowProjectTree(project);
        }
        else ClearProjectTree();
    }
}