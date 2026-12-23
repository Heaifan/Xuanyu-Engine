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
        _dock.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (_workbench.IsSimulating) return;
            var row = e.Source is Control source ? source as TreeViewItem ?? source.GetVisualAncestors().OfType<TreeViewItem>().FirstOrDefault() : null;
            ResourceFocusRequested?.Invoke(!_dock.ShowingDetail && row?.Tag is not PreviewObject);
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
        if (ReferenceEquals(Child, _dock)) Child = null;
    }

    public void SetPage(PageInfo info, string detail, bool externalDock = false, bool resourceOnly = false)
    {
        if (info.Id == PageId.Tools) return;
        bool world = info.Id == PageId.World, terrain = info.Id == PageId.Terrain;
        bool runtime = _workbench.IsSimulating && (world || info.Id == PageId.Simulation);
        if (runtime || !_workbench.IsSimulating)
            RuntimeTree.Refresh(runtime ? _workbench.Simulation.RunningWorld : null, _workbench.Scene.SelectedId);
        if (terrain) _terrainPanel!.Refresh();
        if (_workbench.Project.Current is not null || info.Id == PageId.Project)
        {
            ShowResourceDock(info.Id, externalDock, resourceOnly);
            return;
        }
        _dock.SetDetail(null);
        _projectPanel!.SetWorldTree(false);
        _headerLabel.Text = runtime ? $"运行态实体 · {RuntimeTree.EntityCount}" : world ? "场景树" : info.LeftTitle;
        _scroll.ContextMenu = runtime ? null : world ? _sceneMenu : terrain ? _terrainMenu : null;
        _infoDetail.Text = detail;
        Control content = runtime ? RuntimeTree : world ? _tree : terrain ? _terrainPanel! : _infoPanel;
        if (world && !runtime) _tree.Refresh();
        if (!ReferenceEquals(_scroll.Content, content)) _scroll.Content = content;
        Child = _professional;
    }
}
