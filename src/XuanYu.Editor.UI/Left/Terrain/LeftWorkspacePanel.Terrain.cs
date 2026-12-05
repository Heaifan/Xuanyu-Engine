using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using XuanYu.Editor.Preview;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftWorkspacePanel
{
    private LeftTerrainPanel? _terrainPanel;
    private ContextMenu? _terrainMenu;
    private LeftProjectPanel? _projectPanel;
    private Workbench _workbench = null!;
    private Control _professional = null!;
    private ProjectResourceDock _dock = null!;
    private Grid _sections = null!;
    internal LeftProjectPanel ProjectPanel => _projectPanel!;
    internal ProjectResourceDock ResourceDock => _dock;
    internal event Action<bool>? ResourceFocusRequested;

    public void BindTerrain(Workbench workbench)
    {
        _workbench = workbench;
        _terrainPanel = new LeftTerrainPanel(workbench);
        _terrainMenu = _terrainPanel.CreateTerrainMenu();
        _projectPanel = new LeftProjectPanel(workbench);
        _projectPanel.BindWorldTree(_tree);
        _professional = Child!;
        _dock = new ProjectResourceDock(_projectPanel);
        _sections = new Grid { RowDefinitions = new("*,6,*") };
        _dock.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            var row = e.Source is Control source ? source as TreeViewItem ?? source.GetVisualAncestors().OfType<TreeViewItem>().FirstOrDefault() : null;
            ResourceFocusRequested?.Invoke(row?.Tag is not PreviewObject);
        }, RoutingStrategies.Tunnel);
        _projectPanel.ResourceSelectionChanged += () =>
        {
            if (_workbench.CurrentId == PageId.World && _workbench.Project.Current is not null)
                ResourceFocusRequested?.Invoke(_projectPanel.SelectedNode is not null);
        };
        _professional.AddHandler(InputElement.PointerPressedEvent, (_, _) => ResourceFocusRequested?.Invoke(false), RoutingStrategies.Tunnel);
    }

    internal void ReleaseResourceDock()
    {
        if (ReferenceEquals(Child, _dock) || ReferenceEquals(Child, _sections)) Child = null;
        _sections.Children.Clear();
    }

    public void SetPage(PageInfo info, string detail)
    {
        bool project = info.Id == PageId.Project;
        bool world = info.Id == PageId.World, terrain = info.Id == PageId.Terrain;
        bool unified = world && _workbench.Project.Current is not null;
        bool split = !world && !project && info.Id != PageId.Tools && _workbench.Project.Current is not null;
        _headerLabel.Text = world ? "场景树" : info.LeftTitle;
        _scroll.ContextMenu = world ? _sceneMenu : terrain ? _terrainMenu : null;
        _infoDetail.Text = detail;
        Control content = world ? _tree : terrain ? _terrainPanel! : _infoPanel;
        if (world && !unified) _tree.Refresh();
        if (terrain) _terrainPanel!.Refresh();
        if (!ReferenceEquals(_scroll.Content, content)) _scroll.Content = content;
        _projectPanel!.SetWorldTree(unified);
        if (info.Id == PageId.Tools) return;
        var scope = ProjectWorkspaceScope.ForPage(info.Id);
        _dock.SetWorkspace(scope, project ? "项目资源管理器" : info.Id switch
        { PageId.World => "世界资源管理器", PageId.Terrain => "地形资源管理器", _ => "模拟资源管理器" }, project);
        Control target = project || unified ? _dock : split ? _sections : _professional;
        if (ReferenceEquals(Child, target)) return;
        Child = null; _sections.Children.Clear();
        if (split)
        {
            Grid.SetRow(_dock, 0); Grid.SetRow(_professional, 2);
            var divider = new GridSplitter { ResizeDirection = GridResizeDirection.Rows,
                ResizeBehavior = GridResizeBehavior.PreviousAndNext, ShowsPreview = true, Background = EditorTheme.Border };
            Grid.SetRow(divider, 1); _sections.Children.Add(_dock); _sections.Children.Add(divider); _sections.Children.Add(_professional);
        }
        Child = target;
    }
}