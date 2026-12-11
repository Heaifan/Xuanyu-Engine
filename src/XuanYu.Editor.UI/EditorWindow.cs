using Avalonia;
using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Right;
using XuanYu.Render.Vulkan;
namespace XuanYu.Editor.UI;
public sealed partial class EditorWindow : Window
{
    private readonly Workbench _wb;
    private readonly TopBar _topBar;
    private readonly EditorStatusBar _statusBar = new();
    private readonly LeftWorkspacePanel _leftPanel;
    private readonly ContentControl _rightHost = new();
    private readonly SideCard _otherRight = new("属性检查器");
    private readonly RightPreviewInspector _inspector;
    private readonly RightRuntimeInspector _runtimeInspector = new();
    private ViewportBox? _nativeViewport;
    private ViewportSharedHost? _sharedViewport;
    private bool _wasSimulating;
    public EditorWindow(Workbench wb, VkContext? vk = null)
    {
        _wb = wb;
        Title = "XuanYu Engine · Editor";
        Icon = EditorBrand.CreateWindowIcon();
        Width = 1280; Height = 800;
        MinWidth = 1100; MinHeight = 600;
        Background = EditorTheme.WindowBg;
        Closing += GuardXylWindowClose;
        _topBar = new TopBar(_wb, this, CreateWorldCube, CreateWorldUnit);
        _topBar.SetToolsContent(_xyv.Toolbar);
        _leftPanel = new LeftWorkspacePanel(_wb.Scene, CreateWorldCube, CreateWorldLogicEntity, CreateWorldUnit, DeployWorldXys);
        _leftPanel.BindTerrain(_wb);
        _leftPanel.RuntimeTree.SelectionChanged += (_, _) => { _wb.SelectRuntimeEntity(_leftPanel.RuntimeTree.SelectedId); RefreshRuntimeInspector(); };
        _inspector = new RightPreviewInspector(_wb.Scene,
            id => _sharedViewport?.ReadG07EntityHeights(id),
            (id, target, aboveGround) => _sharedViewport is { } view
                ? view.MoveG07Entity(id, target, aboveGround) : "当前没有可用的 G07 共享视口。");
        _inspector.BindZoc(_wb);
        _leftPanel.OrganizationFocusRequested += _inspector.RevealOrganization;
        Control viewport = new TerrainWorkspaceToolbar(_wb, CreateViewport(vk));
        var root = new Grid { RowDefinitions = new($"78,*,{EditorContainerStyles.StatusHeight}") };
        var workspace = BuildWorkspace(viewport);
        Grid.SetRow(workspace, 1); Grid.SetRow(_statusBar, 2);
        root.Children.Add(_topBar); root.Children.Add(workspace); root.Children.Add(_statusBar);
        Content = root; _wb.Changed += SyncUI;
        SyncUI();
    }
    private void RefreshRuntimeInspector() => _runtimeInspector.Refresh(_wb.Simulation, _leftPanel.RuntimeTree.SelectedId);
    private void SyncUI()
    {
        PageInfo info = _wb.Current;
        if (_wb.IsSimulating && !_wasSimulating) _simulationLabMode = false;
        _wasSimulating = _wb.IsSimulating;
        _topBar.Refresh();
        _statusBar.Refresh(_wb);
        bool isWorld = info.Id == PageId.World;
        bool isTerrain = info.Id == PageId.Terrain;
        bool runtime = _wb.IsSimulating && (isWorld || info.Id == PageId.Simulation);
        if (!IsSimulationLabView) LeaveXylView();
        SetToolsLayout(info.Id == PageId.Tools);
        RefreshSimulationTimeline();
        var (leftDetail, rightDetail) = WorkspaceDetails(info);
        _leftPanel.SetPage(info, leftDetail, IsSimulationLabView, IsWorkflowView);
        if (IsSimulationLabView && _simulationLabHost.Content is XylPanel lab) lab.SetResourceDock(_leftPanel.ResourceDock);
        _leftPanel.IsEnabled = runtime || !_wb.IsSimulating || (!isWorld && !isTerrain);
        _inspector.IsEnabled = !_wb.IsSimulating;
        _inspector.SetViewportSpace(_wb.IsGeoTerrainPreview);
        if (runtime)
        {
            _resourceInspectorActive = false; RefreshResourceInspector();
            RefreshRuntimeInspector(); _rightHost.Content = _runtimeInspector;
        }
        else if (isWorld) _rightHost.Content = _inspector;
        else if (isTerrain) SyncTerrainInspector();
        else
        {
            _otherRight.SetText(info.RightTitle, rightDetail);
            _rightHost.Content = _otherRight;
        }
        _nativeViewport?.UpdateOverlay(info.Title);
    }
    private (string Left, string Right) WorkspaceDetails(PageInfo info) => info.Id switch
    {
        PageId.Project => (
            $"当前编辑场景\n实体：{_wb.Scene.Objects.Count}\n\n项目目录尚未接入。",
            "未选中项目资产。\n\n可通过 TOP 打开或保存 .xyscene 场景；项目资产管理尚未开放。"),
        PageId.Simulation => (
            $"状态：{(!_wb.IsSimulating ? "已停止" : _wb.Simulation.IsPaused ? "已暂停" : "运行中")}\n" +
            $"基础频率：{_wb.Simulation.TickRate} Hz",
            "通过 TOP 开始或停止模拟。\n\n" +
            $"累计 Tick：{_wb.Simulation.TickCount}\n" +
            $"模拟时间：{_wb.Simulation.ElapsedSeconds:0.00} s\n\n" +
            $"运行态实体：{_wb.Simulation.RunningWorld?.Entities.Count ?? 0}"),
        PageId.Tools => (
            "XYV · 玄域矢量编辑器\n\n当前支持 SVG 文档与基本图元编辑。",
            "使用中央画布及图层面板进行编辑。\n\n导出新 SVG 后可在世界页面绑定。"),
        _ => (info.LeftDetail, info.RightDetail)
    };
}