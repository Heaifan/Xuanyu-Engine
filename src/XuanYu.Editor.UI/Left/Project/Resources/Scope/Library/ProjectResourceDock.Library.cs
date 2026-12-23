using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class ProjectResourceDock
{
    private readonly ScrollViewer _libraryScroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, IsVisible = false };
    private readonly StackPanel _libraryRows = new() { Spacing = 1, Margin = new Thickness(4, 2) };

    private void RefreshLibrary(ProjectResourceScope scope)
    {
        _libraryRows.Children.Clear(); _libraryScroll.Content = _libraryRows;
        var nodes = _commands.Snapshot?.Descendants().Where(n => !n.IsDirectory && IncludeAsset(n.Kind, scope)).OrderBy(n => n.Name, StringComparer.OrdinalIgnoreCase).ToArray() ?? [];
        foreach (var node in nodes) _libraryRows.Children.Add(BuildAssetRow(node));
        bool hasLibrary = nodes.Length > 0;
        _browserTabs.SetVisibleCount(hasLibrary ? 2 : 1);
        if (!hasLibrary) SelectLibraryPage(0);
        else if (_browserTabs[1].IsVisible) SelectLibraryPage(_browserTabs[1].IsVisible && _libraryScroll.IsVisible ? 1 : 0);
    }

    private void SelectLibraryPage(int page)
    {
        bool asset = page == 1 && _browserTabs[1].IsVisible;
        bool graphicAsset = asset && _graphicContent.Content is not null && (_scope is ProjectResourceScope.Graphics or ProjectResourceScope.Xyv);
        _browserTabs.Select(asset ? 1 : 0); _treeScroll.IsVisible = !asset;
        _libraryScroll.IsVisible = asset && !graphicAsset; _graphicContent.IsVisible = graphicAsset;
        if (graphicAsset) _refreshGraphics?.Invoke();
    }

    private static bool IncludeAsset(ProjectResourceKind kind, ProjectResourceScope scope) => scope switch
    {
        ProjectResourceScope.Xys or ProjectResourceScope.Entities => kind == ProjectResourceKind.XysAsset,
        ProjectResourceScope.Xyl => kind is ProjectResourceKind.XylObject or ProjectResourceKind.XylModel or ProjectResourceKind.XylCompositeModel or ProjectResourceKind.XylExperiment,
        ProjectResourceScope.Xyr or ProjectResourceScope.Workflow => kind == ProjectResourceKind.XyrWorkflow,
        ProjectResourceScope.Xyv or ProjectResourceScope.Graphics => kind == ProjectResourceKind.Vector,
        ProjectResourceScope.Simulation => kind is ProjectResourceKind.XylObject or ProjectResourceKind.XylModel or ProjectResourceKind.XylCompositeModel or ProjectResourceKind.XylExperiment or ProjectResourceKind.XyrWorkflow,
        ProjectResourceScope.All => kind is ProjectResourceKind.XysAsset or ProjectResourceKind.XylObject or ProjectResourceKind.XylModel or ProjectResourceKind.XylCompositeModel or ProjectResourceKind.XylExperiment or ProjectResourceKind.XyrWorkflow or ProjectResourceKind.Vector,
        _ => false
    };

    private Border BuildAssetRow(ProjectFileNode node)
    {
        var title = new TextBlock { Text = node.Name, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var type = new TextBlock { Text = node.Kind.ToString(), FontSize = 10, Foreground = EditorTheme.TextSub, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0) };
        var cells = new Grid { ColumnDefinitions = new("21,*,Auto"), Height = 26, Children = { LeftSvgIcon.CreateFile(node) } };
        Grid.SetColumn(title, 1); cells.Children.Add(title); Grid.SetColumn(type, 2); cells.Children.Add(type);
        var row = new Border { Background = Brushes.Transparent, Padding = new Thickness(2, 0), Child = cells };
        ToolTip.SetTip(row, node.Path); row.PointerEntered += (_, _) => row.Background = EditorTheme.Hover; row.PointerExited += (_, _) => row.Background = Brushes.Transparent;
        row.PointerPressed += (_, e) => { if (!e.GetCurrentPoint(row).Properties.IsLeftButtonPressed) return; if (e.ClickCount == 2) _commands.OpenToolResource(node.Path); else _commands.LocateToolResource(node.Path); };
        return row;
    }
}