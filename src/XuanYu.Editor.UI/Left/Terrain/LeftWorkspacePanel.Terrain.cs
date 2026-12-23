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
    internal RuntimeEntityTree RuntimeTree { get; } = new();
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
        BuildRuntimeTabs();
        _dock.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (_workbench.IsSimulating) return;
            var row = e.Source is Control source ? source as TreeViewItem ?? source.GetVisualAncestors().OfType<TreeViewItem>().FirstOrDefault() : null;
            ResourceFocusRequested?.Invoke(row?.Tag is not PreviewObject);
        }, RoutingStrategies.Tunnel);
        _projectPanel.ResourceSelectionChanged += () =>
        {
            if (!_workbench.IsSimulating && _workbench.CurrentId == PageId.World && _workbench.Project.Current is not null)
                ResourceFocusRequested?.Invoke(_projectPanel.SelectedNode is not null);
        };
        _professional.AddHandler(InputElement.PointerPressedEvent, (_, _) => ResourceFocusRequested?.Invoke(false), RoutingStrategies.Tunnel);
    }

    internal void ReleaseResourceDock()
    {
        if (ReferenceEquals(Child, _dock) || ReferenceEquals(Child, _sections) || ReferenceEquals(Child, _runtimeTabs)) Child = null;
        _sections.Children.Clear();
        ReleaseRuntimeTabs();
    }

    public void SetPage(PageInfo info, string detail, bool externalDock = false, bool resourceOnly = false)
    {
        bool project = info.Id == PageId.Project;
        bool world = info.Id == PageId.World, terrain = info.Id == PageId.Terrain;
        bool runtime = _workbench.IsSimulating && (world || info.Id == PageId.Simulation);
        if (runtime || !_workbench.IsSimulating)
            RuntimeTree.Refresh(runtime ? _workbench.Simulation.RunningWorld : null, _workbench.Scene.SelectedId);
        bool unified = world && !runtime && _workbench.Project.Current is not null;
        bool simulationDock = info.Id == PageId.Simulation && _workbench.Project.Current is not null;
        bool split = !simulationDock && !resourceOnly && (!world || runtime) && !project && info.Id != PageId.Tools && _workbench.Project.Current is not null;
        _headerLabel.Text = runtime ? $"运行态实体 · {RuntimeTree.EntityCount}" : world ? "场景树" : info.LeftTitle;
        _scroll.ContextMenu = runtime ? null : world ? _sceneMenu : terrain ? _terrainMenu : null;
        _infoDetail.Text = detail;
        Control content = runtime ? RuntimeTree : world ? _tree : terrain ? _terrainPanel! : _infoPanel;
        if (world && !unified && !runtime) _tree.Refresh();
        if (terrain) _terrainPanel!.Refresh();
        if (!ReferenceEquals(_scroll.Content, content)) _scroll.Content = content;
        _projectPanel!.SetWorldTree(unified);
        _dock.SetRuntimeBrowsing(runtime);
        if (info.Id == PageId.Tools) return;
        var scope = externalDock && info.Id == PageId.Simulation ? ProjectResourceScope.Xyl :
            resourceOnly && info.Id == PageId.Simulation ? ProjectResourceScope.Workflow : ProjectWorkspaceScope.ForPage(info.Id);
        _dock.SetWorkspace(scope, project ? "项目资源管理器" : info.Id switch
        { PageId.World => "世界资源浏览器", PageId.Terrain => "地形资源浏览器", _ => externalDock ? "XYL 资源浏览器" : resourceOnly ? "机制资源浏览器" : "模拟资源浏览器" }, project);
        if (externalDock) { ReleaseResourceDock(); return; }
        bool tabs = simulationDock && runtime && !resourceOnly;
        Control target = tabs ? _runtimeTabs : project || unified || resourceOnly || simulationDock ? _dock : split ? _sections : _professional;
        if (ReferenceEquals(Child, target)) return;
        Child = null; _sections.Children.Clear(); ReleaseRuntimeTabs();
        if (tabs) AttachRuntimeTabs();
        else if (split)
        {
            Grid.SetRow(_dock, 0); Grid.SetRow(_professional, 2);
            var divider = new GridSplitter { ResizeDirection = GridResizeDirection.Rows,
                ResizeBehavior = GridResizeBehavior.PreviousAndNext, ShowsPreview = true, Background = EditorTheme.Border };
            Grid.SetRow(divider, 1); _sections.Children.Add(_dock); _sections.Children.Add(divider); _sections.Children.Add(_professional);
        }
        Child = target;
    }
}