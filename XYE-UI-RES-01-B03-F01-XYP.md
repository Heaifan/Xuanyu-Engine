# XYE-UI-RES-01-B03-F01｜全局菜单、双行工具栏与五工作域导航

日期：2026-12-23；状态：**BLOCKED（原生 PowerShell Parser 未执行）——完整候选稿，不是正式放行。**

## 1. 基线与保护

- E6 / 44dfb3af2afed40df23c54eacb6ba96c4a0f8fe6；原 B02 实际验收记录：2355 源码、治理 0、1490 PASS / 0 FAIL、Release 0W0E、run 同步与 GUI 通过。均为继承基线，不是本批结果。
- 依据本对话提供的 B03-00-R01-COLLECT（1256 个文件段）、UI-01 原件、UI-02～05 冻结归档、UI-06 冻结增量规范与 XYP V2.2。UI-06 优先覆盖旧版顶部设计；UI-02 公共主题、UI-03 双库、UI-04 检查器、UI-05 专业台内部不重建。
- 只替换下列采集版本的文件；新增仅一个窗口装饰单一职责文件。现有 dirty 工作区不还原、不 stash、不提交、不推送，非清单文件不改。原文件逐个 SHA256 前置保护；不得混装或强行覆盖。
- 保护资产协议、GUID、数学模型、XYR 确定性、渲染架构、自动保存、运行态及 B02 紧凑主题。禁止 Codex、新命令框架、Gallery、Avalonia 重封装。

## 2. 实际接线路径及范围

| 原入口 | 本批目标 | 原业务实现 |
|---|---|---|
| 地图菜单 5 项 | 文件 → 地形数据 | TerrainFileMenu.Create（导入 NASADEM、导出 XYTerrain、打开 XYMAP、保存、另存为） |
| 第一行历史标识 | 品牌、文件/编辑/视图/运行/帮助、五域、窗口按钮 | TopMenuBar / TopPageTabs / Workbench.SwitchTo |
| 第二行模拟工具 | 全域右侧开始/恢复、暂停、停止、单步、运行时倍速与时间 | 同一 SimulationMenu；不新开计时器 |
| 项目顶部元素/组合/导入 SVG | 元素、组合进入 XYV 工具栏；文件中保留专用 SVG 导入 | CreateSymbolPage / ImportGraphicResourcesAsync |
| 世界创建立方体/单位 | 左侧场景树已有右键创建 | LeftSceneTree.AddCreateItems（立方体、无网格实体、单位、XYS 实体） |
| 世界/模拟顶部控制域 | 视图 → 控制域 | ToggleZoc、AssignSelectedZoc、ClearZocSlots |
| 最近打开 | 文件 → 最近打开 | LeftProjectPanel.Recent / OpenRecentAsync，不另建持久化 |

本批实现五工作域现有按钮及 Alt+1～5、新建项目 Ctrl+Shift+N（原 Ctrl+N 替换）。文件菜单使用真实命令，保存场景仍遵循原世界页面作用域。跨专业“保存当前资产/保存全部资产”、全局 F6/F7/F8/Shift+F6、完整焦点冲突表、地形五模式及专业内部布局、底部停靠和其余 UI-06 条目不在本批完成：不存在已核实的跨专业保存全量接口，不把保存场景伪装成全部保存，留 B03 后续统一。专业下拉选择器保留，以维持 XYS、XYL、XYR 专业子视图到达性。窗口装饰采用已有 BorderOnly 原生边框方式；Windows/Linux 拖动、最大化和高 DPI 尚未实测。

## 3. XY Paste 施工清单

01 REPLACE src/XuanYu.Editor.UI/Top/Navigation/TopBar.cs
02 CREATE src/XuanYu.Editor.UI/Top/Navigation/TopWindowChrome.cs
03 REPLACE src/XuanYu.Editor.UI/Shell/Window/EditorWindow.cs
04 REPLACE src/XuanYu.Editor.UI/Top/Navigation/TopMenuBar.cs
05 REPLACE src/XuanYu.Editor.UI/Top/Persistence/SceneFileMenu.cs
06 REPLACE src/XuanYu.Editor.UI/Top/Navigation/TopPageTabs.cs
07 REPLACE src/XuanYu.Editor.UI/Top/Tools/TopToolRow.cs
08 REPLACE src/XuanYu.Editor.UI/Top/Tools/TopToolRow.Workspaces.cs
09 REPLACE src/XuanYu.Editor.UI/Top/Simulation/Toolbar/TopToolRow.SimulationTime.cs
10 REPLACE src/XuanYu.Editor.UI/Top/Zoc/TopToolRow.Zoc.cs
11 REPLACE src/XuanYu.Editor.UI/Top/Project/TopToolRow.ProjectGraphics.cs
12 REPLACE src/XuanYu.Editor.UI/Project/WorkspaceCenter/EditorWindow.ProjectCenter.cs
13 REPLACE src/XuanYu.Editor.UI/Viewport/Integration/Vector/Shell/Workspace/XyvPanel.Toolbar.cs

## 4. 完整源码

### 01 REPLACE src/XuanYu.Editor.UI/Top/Navigation/TopBar.cs

源码行数：74；安装 SHA256：`cab21a309d123f61332b263e78c530af6ae43135382ef763937d7837ce89347e`。
功能与变更：顶栏组合；保留原关闭自动保存，第一行菜单/工作域/窗口控制，第二行工具；不处理窗口业务或模拟内部。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 74 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 01 src/XuanYu.Editor.UI/Top/Navigation/TopBar.cs
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

public sealed class TopBar : Border
{
    private readonly TopPageTabs _pages;
    private readonly TopToolRow _tools;
    private readonly SceneFileCommands _scene;
    internal SimulationMenu Simulation { get; }

    public TopBar(Workbench wb, Window owner)
    {
        Background = EditorTheme.PanelBg; BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(0, 0, 0, 1);
        var first = new Grid { ColumnDefinitions = new("Auto,*,Auto"), Margin = new Thickness(6, 0) };
        var scene = _scene = new SceneFileCommands(owner, wb);
        owner.Closing += (_, e) =>
        {
            if (e.Cancel || wb.Project.Current is null) return;
            try
            {
                if (wb.IsSimulating) wb.StopSimulation();
                wb.Log.Write("[XYA/退出] 开始自动保存活动场景。");
                wb.SaveProjectScene();
                wb.Log.Write("[XYA/退出] 自动保存成功。");
            }
            catch (Exception error)
            {
                e.Cancel = true;
                wb.Log.Write($"[XYA/退出] 场景保存失败，已取消退出：{error.Message}");
            }
        };
        var simulation = Simulation = new SimulationMenu(owner, wb);
        var menu = TopMenuBar.Create(owner, wb, scene, simulation);
        menu.HorizontalAlignment = HorizontalAlignment.Left;
        var left = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center, Spacing = 6, Children = { EditorBrand.CreateImage(24), menu } };
        _pages = new TopPageTabs(wb);
        owner.KeyDown += _pages.HandleKeyDown;
        Grid.SetColumn(_pages, 1);
        var windowCommands = TopWindowChrome.Create(owner, first);
        Grid.SetColumn(windowCommands, 2);
        first.Children.Add(left); first.Children.Add(_pages); first.Children.Add(windowCommands);
        _tools = new TopToolRow(wb, scene, simulation);
        var root = new Grid { RowDefinitions = new("36,36") };
        Grid.SetRow(_tools, 1); root.Children.Add(first); root.Children.Add(_tools); Child = root;
        Refresh();
    }

    internal void BindProject(LeftProjectPanel commands)
    {
        commands.OpenSceneAsync = _scene.OpenAsync;
        _tools.BindProject(commands);
    }
    internal void BindProjectGraphics(Action<int> navigate) => _tools.BindProjectGraphics(navigate);
    internal void BindWorldEntity(Action open, Action close, Action<int> navigate) => _tools.BindWorldEntity(open, close, navigate);
    internal void SetWorldEntityContent(Control? content) => _tools.SetWorldEntityContent(content);
    internal void SetWorldEntityActive(bool active) => _tools.SetWorldEntityActive(active);
    internal void BindSimulationLab(Action open, Action close, Action<int> navigate) => _tools.BindSimulationLab(open, close, navigate);
    internal void SetSimulationLabContent(Control? content) => _tools.SetSimulationLabContent(content);
    internal void SetSimulationLabActive(bool active) => _tools.SetSimulationLabActive(active);
    internal void BindWorkflow(Action open, Action close, Action<int> navigate) => _tools.BindWorkflow(open, close, navigate);
    internal void SetWorkflowContent(Control? content) => _tools.SetWorkflowContent(content);
    internal void SetWorkflowActive(bool active) => _tools.SetWorkflowActive(active);
    internal void SetToolsContent(Control content) => _tools.SetToolsContent(content);
    public void Refresh() { _pages.Refresh(); _tools.Refresh(); }
}
```

### 02 CREATE src/XuanYu.Editor.UI/Top/Navigation/TopWindowChrome.cs

源码行数：47；安装 SHA256：`8ef043c898d872ca57cf550a139590287b0f65a6384c2ef61500e267a69bb5ed`。
功能与变更：窗口装饰及窗口按钮；复用 EditorDialogChrome 已证实的 BorderOnly 与 BeginMoveDrag；系统关闭继续触发原 Closing。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 47 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 02 src/XuanYu.Editor.UI/Top/Navigation/TopWindowChrome.cs
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal static class TopWindowChrome
{
    internal static Control Create(Window owner, Grid titleRow)
    {
        owner.WindowDecorations = WindowDecorations.BorderOnly;
        titleRow.Background = Brushes.Transparent;
        titleRow.PointerPressed += (_, e) =>
        {
            if (!ReferenceEquals(e.Source, titleRow) ||
                !e.GetCurrentPoint(titleRow).Properties.IsLeftButtonPressed) return;
            if (e.ClickCount == 2) ToggleMaximize(owner);
            else owner.BeginMoveDrag(e);
            e.Handled = true;
        };
        var minimize = Button("—", "最小化", () => owner.WindowState = WindowState.Minimized);
        var maximize = Button("□", "最大化 / 还原", () => ToggleMaximize(owner));
        var close = Button("×", "关闭", () => owner.Close());
        return new StackPanel { Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center, Spacing = 2,
            Children = { minimize, maximize, close } };
    }

    private static void ToggleMaximize(Window owner) =>
        owner.WindowState = owner.WindowState == WindowState.Maximized
            ? WindowState.Normal : WindowState.Maximized;

    private static Button Button(string content, string label, Action action)
    {
        var button = new Button { Content = content };
        EditorControlStyles.ApplyButton(button);
        button.Width = button.MinWidth = 32;
        button.Height = button.MinHeight = 28;
        button.Padding = new Thickness(0);
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
        button.Click += (_, _) => action();
        return button;
    }
}
```

### 03 REPLACE src/XuanYu.Editor.UI/Shell/Window/EditorWindow.cs

源码行数：100；安装 SHA256：`e4ce4c35ce3c1a2699c2d2e10616dfc7370e8bac40af3f37f9f5f92b537b9f19`。
功能与变更：主窗口装配；同步 72 DIP 顶部预留，保留左树创建回调、视口和检查器。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 100 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 03 src/XuanYu.Editor.UI/Shell/Window/EditorWindow.cs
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
        _topBar = new TopBar(_wb, this);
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
        var root = new Grid { RowDefinitions = new($"72,*,{EditorContainerStyles.StatusHeight}") };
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
            "未选中项目资产。\n\n可通过 TOP 打开或保存 .xyscn 场景；项目资产管理尚未开放。"),
        PageId.Simulation => (
            "请先打开项目。",
            $"状态：{(!_wb.IsSimulating ? "已停止" : _wb.Simulation.IsPaused ? "已暂停" : "运行中")}\n" +
            $"基础频率：{_wb.Simulation.TickRate} Hz\n\n" +
            $"累计 Tick：{_wb.Simulation.TickCount}\n" +
            $"模拟时间：{_wb.Simulation.ElapsedSeconds:0.00} s\n\n" +
            $"运行态实体：{_wb.Simulation.RunningWorld?.Entities.Count ?? 0}"),
        PageId.Tools => (
            "XYV · 玄域矢量编辑器\n\n当前支持 SVG 文档与基本图元编辑。",
            "使用中央画布及图层面板进行编辑。\n\n导出新 SVG 后可在世界页面绑定。"),
        _ => (info.LeftDetail, info.RightDetail)
    };
}
```

### 04 REPLACE src/XuanYu.Editor.UI/Top/Navigation/TopMenuBar.cs

源码行数：84；安装 SHA256：`309fa225961ead76b3d863884f1bc81e10c1a3855d41194ce0176931313e25a5`。
功能与变更：五个主菜单；控制域归视图；运行菜单保留原实例与状态，地图迁移至文件。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 84 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 04 src/XuanYu.Editor.UI/Top/Navigation/TopMenuBar.cs
using Avalonia;
using Avalonia.Layout;
using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

internal static class TopMenuBar
{
    public static Menu Create(Window owner, Workbench wb,
        SceneFileCommands scene, SimulationMenu simulation)
    {
        var reset = new MenuItem { Header = "恢复窗口尺寸" };
        reset.Click += (_, _) =>
        {
            owner.WindowState = WindowState.Normal;
            owner.Width = 1280;
            owner.Height = 800;
        };
        var history = new WorkspaceHistoryCommands(owner, wb);
        var run = new MenuItem { Header = "运行", ItemsSource = simulation.Create() };
        void RefreshProjectMenus()
        { run.IsEnabled = !wb.RequireProjectForWorkspace || wb.Project.Current is not null; }
        wb.Project.Changed += RefreshProjectMenus; RefreshProjectMenus();
        return new Menu
        {
            Background = EditorTheme.PanelBg,
            Foreground = EditorTheme.TextMain,
            ItemsSource = new MenuItem[]
            {
                new() { Header = "文件", ItemsSource = SceneFileMenu.Create(owner, wb, scene) },
                new() { Header = "编辑", ItemsSource = history.Create() },
                new()
                {
                    Header = "视图",
                    ItemsSource = new MenuItem[]
                    {
                        reset, CreateWorkspaceMenu(wb), GeoOverlayViewMenu.Create(wb),
                        ViewportEnvironmentViewMenu.Create(wb), TopToolRow.CreateZocMenu(wb)
                    }
                },
                run,
                new() { Header = "帮助", ItemsSource = new[] { CreateAbout(owner) } }
            }
        };
    }

    private static MenuItem CreateWorkspaceMenu(Workbench wb)
    {
        var pages = PageCatalog.All.Select(page =>
        {
            var item = new MenuItem { Header = page.Title };
            item.Click += (_, _) => wb.SwitchTo(page.Id);
            return item;
        }).ToArray();
        return new MenuItem { Header = "工作区", ItemsSource = pages };
    }

    private static MenuItem CreateAbout(Window owner)
    {
        var item = new MenuItem { Header = "关于玄域引擎" };
        item.Click += async (_, _) =>
        {
            var dialog = new Window { Title = "关于玄域引擎", Width = 360,
                SizeToContent = SizeToContent.Height, CanResize = false,
                ShowInTaskbar = false, Icon = EditorBrand.CreateWindowIcon(),
                WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var close = new Button { Content = "关闭", HorizontalAlignment = HorizontalAlignment.Right };
            close.Click += (_, _) => dialog.Close();
            var content = new StackPanel { Margin = new Thickness(16), Spacing = 10,
                Children = { EditorBrand.CreateImage(72),
                    new TextBlock { Text = "玄域引擎", FontSize = 20,
                        HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock { Text = "XuanYu Engine · Editor", FontSize = 16,
                        HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock { Text = $"UI 程序集版本：{typeof(EditorWindow).Assembly.GetName().Version}\n.NET：{Environment.Version}" }, close } };
            dialog.Content = EditorDialogChrome.Frame(dialog, content);
            await dialog.ShowDialog(owner);
        };
        return item;
    }
}
```

### 05 REPLACE src/XuanYu.Editor.UI/Top/Persistence/SceneFileMenu.cs

源码行数：86；安装 SHA256：`f991abaed17412088166cac2bef59122386eb0e66cf42d8870658eed1b6adcb4`。
功能与变更：文件菜单与既有快捷键；五个地形操作完整复用，最近项目复用现有列表与打开入口；不编造全资产保存。 专用 SVG 多选导入单独迁入文件，保留原元素校验。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 86 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 05 src/XuanYu.Editor.UI/Top/Persistence/SceneFileMenu.cs
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Top.Terrain;

namespace XuanYu.Editor.UI.Top.Persistence;

internal static class SceneFileMenu
{
    public static object[] Create(Window owner, Workbench wb, SceneFileCommands commands)
    {
        var open = Item("打开场景...", commands.OpenAsync);
        var save = Item("保存场景", commands.SaveAsync);
        var saveAs = Item("场景另存为...", commands.SaveAsAsync);
        var exit = new MenuItem { Header = "退出" }; exit.Click += (_, _) => owner.Close();
        var separator = new Separator();
        var terrain = new MenuItem { Header = "地形数据", ItemsSource = TerrainFileMenu.Create(owner, wb) };
        if (owner is not EditorWindow editor) return [open, save, saveAs, terrain, separator, exit];
        var create = Item("新建项目    Ctrl+Shift+N", () => editor.ProjectCommands.NewProjectAsync());
        var load = Item("打开项目    Ctrl+O", () => editor.ProjectCommands.OpenProjectAsync());
        var close = Item("关闭项目    Ctrl+Shift+W", () => editor.ProjectCommands.CloseProjectAsync());
        var folder = Item("打开项目目录", () => editor.ProjectCommands.ShowProjectDirectoryAsync());
        var refresh = Item("刷新资源    F5", () => editor.ProjectCommands.RefreshProjectAsync());
        var svg = Item("导入 SVG 为元素…", async () =>
        {
            var panel = editor.ProjectCommands;
            if ((panel.SelectedNode ?? panel.Snapshot) is { } node) await panel.ImportGraphicResourcesAsync(node);
        });
        var recent = new MenuItem { Header = "最近打开" };
        owner.Opened += (_, _) =>
        {
            var panel = editor.ProjectCommands;
            void RefreshRecent() => recent.ItemsSource = panel.Recent.Select(entry =>
                Item(entry.Name, () => panel.OpenRecentAsync(entry.RootPath))).ToArray();
            panel.RecentChanged += RefreshRecent;
            wb.Project.Changed += RefreshRecent; RefreshRecent();
        };
        void Refresh()
        {
            bool project = wb.CurrentId == PageId.Project && !wb.IsSimulating;
            bool active = wb.Project.Current is not null;
            bool toolStartup = wb.CurrentId == PageId.Tools && !active && !wb.IsSimulating;
            create.IsEnabled = load.IsEnabled = recent.IsEnabled = !wb.IsSimulating && !active;
            close.IsEnabled = folder.IsEnabled = !wb.IsSimulating && active;
            svg.IsEnabled = active && !wb.IsSimulating;
            terrain.IsEnabled = !wb.IsSimulating && (!wb.RequireProjectForWorkspace || active);
            refresh.IsVisible = project || toolStartup;
            refresh.Header = active ? "刷新资源    F5" : "刷新最近项目    F5";
            open.IsVisible = (project || wb.CurrentId == PageId.World) && !wb.IsSimulating;
            save.IsVisible = saveAs.IsVisible = active && wb.CurrentId == PageId.World && !wb.IsSimulating;
            separator.IsVisible = project || toolStartup || wb.CurrentId == PageId.World;
        }
        owner.KeyDown += async (_, e) =>
        {
            if (e.Handled || wb.IsSimulating || e.Source is TextBox ||
                owner.FocusManager?.GetFocusedElement() is TextBox or NumericUpDown or ComboBox) return;
            bool active = wb.Project.Current is not null;
            if (wb.CurrentId == PageId.World && active)
            {
                if (e.Key == Key.F5 && e.KeyModifiers == KeyModifiers.None)
                { e.Handled = true; await editor.ProjectCommands.RefreshProjectAsync(); return; }
                if (e.Key == Key.S && e.KeyModifiers == KeyModifiers.Control)
                { e.Handled = true; await commands.SaveAsync(); return; }
            }
            if (e.Key == Key.F5 && wb.CurrentId != PageId.Project &&
                !(wb.CurrentId == PageId.Tools && !active)) return;
            Func<Task>? action = (e.Key, e.KeyModifiers, active) switch
            {
                (Key.N, KeyModifiers.Control | KeyModifiers.Shift, false) => editor.ProjectCommands.NewProjectAsync,
                (Key.O, KeyModifiers.Control, false) => editor.ProjectCommands.OpenProjectAsync,
                (Key.W, KeyModifiers.Control | KeyModifiers.Shift, true) => editor.ProjectCommands.CloseProjectAsync,
                (Key.F5, KeyModifiers.None, _) => editor.ProjectCommands.RefreshProjectAsync,
                _ => null
            };
            if (action is null) return; e.Handled = true; await action();
        };
        wb.Changed += Refresh; wb.Project.Changed += Refresh; Refresh();
        return [create, load, recent, close, folder, refresh, open, save, saveAs, svg, terrain, separator, exit];
    }

    private static MenuItem Item(string label, Func<Task> action)
    {
        var item = new MenuItem { Header = label };
        item.Click += async (_, _) => await action(); return item;
    }
}
```

### 06 REPLACE src/XuanYu.Editor.UI/Top/Navigation/TopPageTabs.cs

源码行数：65；安装 SHA256：`e4e2c6370e81cacbd27ad86b646ed4e0dec94a7dd6161ce57c823ca441c60573`。
功能与变更：五工作域按钮及 Alt+1～5 导航；唯一页面切换入口 Workbench.SwitchTo。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 65 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 06 src/XuanYu.Editor.UI/Top/Navigation/TopPageTabs.cs
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

internal sealed class TopPageTabs : StackPanel
{
    private readonly Workbench _wb;
    private readonly Dictionary<PageId, Button> _buttons = [];

    public TopPageTabs(Workbench wb)
    {
        _wb = wb;
        Orientation = Orientation.Horizontal;
        Spacing = 4;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;

        foreach (PageInfo page in PageCatalog.All)
        {
            string label = page.Id switch
            {
                PageId.Project => "项目",
                PageId.World => "世界",
                PageId.Terrain => "地形",
                PageId.Simulation => "模拟",
                _ => "工具"
            };
            var button = new Button { Content = label };
            EditorControlStyles.ApplyButton(button);
            ToolTip.SetTip(button, $"{label}  Alt+{(int)page.Id + 1}");
            PageId id = page.Id;
            button.Click += (_, _) => _wb.SwitchTo(id);
            _buttons[id] = button;
            Children.Add(button);
        }
    }

    internal void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.KeyModifiers != KeyModifiers.Alt ||
            e.Source is TextBox or NumericUpDown or ComboBox) return;
        int index = e.Key switch
        {
            Key.D1 => 0, Key.D2 => 1, Key.D3 => 2, Key.D4 => 3, Key.D5 => 4, _ => -1
        };
        if (index < 0) return;
        e.Handled = true;
        _wb.SwitchTo(PageCatalog.All[index].Id);
    }

    public void Refresh()
    {
        foreach ((PageId id, Button button) in _buttons)
        {
            bool active = id == _wb.CurrentId;
            TopToolRow.Paint(button, active);
            button.FontWeight = active ? FontWeight.SemiBold : FontWeight.Normal;
        }
    }
}
```

### 07 REPLACE src/XuanYu.Editor.UI/Top/Tools/TopToolRow.cs

源码行数：91；安装 SHA256：`145a4c7c0f2a6ed0bd6917284e0b1905c08f98a3c7cc825db11b88d2b783861d`。
功能与变更：工具栏左右分区；专业工具继续走原滚动容器，模拟全局区独立定位，不复制面板。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 91 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 07 src/XuanYu.Editor.UI/Top/Tools/TopToolRow.cs
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow : Border
{
    private readonly Workbench _wb;
    private readonly StackPanel _project = MakePanel(), _world = MakePanel(),
        _terrain = MakePanel(), _simulation = MakePanel(), _tools = MakePanel();
    private readonly StackPanel _globalSimulation = MakePanel();

    public TopToolRow(Workbench wb, SceneFileCommands scene, SimulationMenu simulation)
    {
        _wb = wb;
        Background = EditorTheme.PanelHeaderBg;
        BorderBrush = EditorTheme.Border;
        BorderThickness = new Thickness(0, 1, 0, 0);
        Padding = new Thickness(8, 2);
        BuildProject(scene); BuildWorld(); BuildTerrain();
        BuildSimulation(simulation); BuildTools();
        var panels = new Grid();
        foreach (var panel in new[] { _project, _world, _terrain, _simulation, _tools, _worldEntityTools, _simulationLabTools, _workflowTools })
            panels.Children.Add(panel);
        var scroll = new ScrollViewer
        {
            Content = panels, ClipToBounds = true,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        var row = new Grid { ColumnDefinitions = new("*,Auto"), Children = { scroll } };
        Grid.SetColumn(_globalSimulation, 1);
        row.Children.Add(_globalSimulation); Child = row;
        wb.Project.Changed += RefreshSimulationTimeControls;
    }

    public void Refresh()
    {
        _project.IsVisible = _wb.CurrentId == PageId.Project;
        RefreshWorldEntityVisibility();
        _terrain.IsVisible = _wb.CurrentId == PageId.Terrain;
        RefreshSimulationLabVisibility();
        _tools.IsVisible = _wb.CurrentId == PageId.Tools;
        RefreshTerrain(); RefreshWorkspaces();
    }

    internal void SetToolsContent(Control content) { _tools.Children.Clear(); _tools.Children.Add(content); }
    private static StackPanel MakePanel() => new() { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };

    private static Button Add(StackPanel panel, string label, Action? action = null)
    {
        var button = new Button();
        ConfigureCompactTool(button, label, toolbar: true);
        if (action is not null) button.Click += (_, _) => action();
        panel.Children.Add(button);
        return button;
    }

    internal static void StyleButton(Button button)
    {
        EditorControlStyles.ApplyButton(button);
        button.Focusable = false;
        button.Resources["ButtonBackgroundDisabled"] = Brushes.Transparent;
        button.Resources["ButtonBorderBrushDisabled"] = Brushes.Transparent;
        button.Resources["ButtonForegroundDisabled"] = EditorTheme.TextMuted;
        Paint(button, false);
    }
    private static void AddUnavailable(StackPanel panel, params string[] labels) { foreach (string label in labels) Add(panel, label).IsVisible = false; }
    private static void Divide(StackPanel panel) => panel.Children.Add(EditorContainerLayout.Divider());

    internal static void Paint(Button button, bool active)
    {
        button.Background = active ? EditorTheme.AccentSoft : EditorTheme.TabIdle;
        button.Foreground = active ? EditorTheme.Accent : EditorTheme.TextMain;
        button.BorderBrush = active ? EditorTheme.Accent : EditorTheme.Border;
        button.Resources["ButtonBackgroundPointerOver"] = active ? EditorTheme.AccentSoft : EditorTheme.Hover;
        button.Resources["ButtonForegroundPointerOver"] = button.Foreground;
        button.Resources["ButtonBorderBrushPointerOver"] = button.BorderBrush;
        if (!button.Classes.Contains("top-command")) return;
        var panel = (StackPanel)button.Content!;
        ((Path)panel.Children[0]).Stroke = button.Foreground;
        ((TextBlock)panel.Children[1]).Foreground = button.Foreground;
    }
}
```

### 08 REPLACE src/XuanYu.Editor.UI/Top/Tools/TopToolRow.Workspaces.cs

源码行数：84；安装 SHA256：`07ca0294bf973dcb473428da0a6f1dd13f736f7801d3c58a2d205b469ae81ae9`。
功能与变更：现有专业工具装配；去除重复创建与 ZOC 工具行入口，左资源树右键和场景命令不变。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 84 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 08 src/XuanYu.Editor.UI/Top/Tools/TopToolRow.Workspaces.cs
using Avalonia.Controls;
using XuanYu.Editor.Preview;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    private Button _worldGrid = null!, _sky = null!;
    private Button _select = null!, _translate = null!, _rotate = null!, _scale = null!, _ground = null!;
    private Button _start = null!, _stop = null!;
    private Button _openScene = null!, _saveScene = null!;
    private Button[] _projectStart = [], _projectOpen = [];

    private void BuildProject(SceneFileCommands scene)
    {
        _openScene = Add(_world, "打开场景"); _openScene.Click += async (_, _) => await scene.OpenAsync();
        _saveScene = Add(_world, "保存场景"); _saveScene.Click += async (_, _) => await scene.SaveAsync();
        Divide(_world);
    }

    internal void BindProject(LeftProjectPanel commands)
    {
        _projectStart = [ProjectButton("新建项目", "新建", "M2 4H6L8 6H14V14H2Z M8 8V12 M6 10H10", commands.NewProjectAsync),
            ProjectButton("打开项目", "打开", "M1 5H6L8 7H15L12 14H1Z M1 5V2H7L9 5H14", commands.OpenProjectAsync)];
        _projectOpen = [ProjectButton("关闭项目", "关闭", "M2 3H14V13H2Z M5 5L11 11 M11 5L5 11", commands.CloseProjectAsync),
            ProjectButton("打开项目目录", "目录", "M1 5H6L8 7H15L12 14H1Z", commands.ShowProjectDirectoryAsync),
            ProjectButton("刷新资源", "刷新", "M13 5A6 6 0 1 0 14 10 M9 5H14V1", commands.RefreshProjectAsync),
            ProjectButton("新建文件夹", "新目录", "M1 5H6L8 7H15V14H1Z M8 8V12 M6 10H10", commands.NewFolderAsync),
            ProjectButton("新建文件", "新文件", "M3 1H10L14 5V15H3Z M8 6V12 M5 9H11", commands.NewResourceAsync),
            ProjectButton("导入文件", "导入", "M2 6V14H14V6 M8 11V1 M4 7L8 11L12 7", commands.ImportResourcesAsync),
            ProjectButton("导出原文件", "导出", "M2 6V14H14V6 M8 1V11 M4 5L8 1L12 5", commands.ExportResourcesAsync)];
        _wb.Project.Changed += RefreshProjectButtons; RefreshProjectButtons();
    }

    private Button ProjectButton(string label, string compact, string geometry, Func<Task> action)
    {
        var button = new Button(); EditorToolStyles.Configure(button, label, geometry, compact, toolbar: true);
        button.Click += async (_, _) => await action(); _project.Children.Add(button); return button;
    }

    private void RefreshProjectButtons()
    {
        bool edit = !_wb.IsSimulating, open = _wb.Project.Current is not null;
        foreach (var button in _projectStart) button.IsVisible = edit && !open;
        foreach (var button in _projectOpen) button.IsVisible = edit && open;
    }

    private void BuildWorld()
    {
        _select = Add(_world, "选择", () => _wb.SetG07TranslateMode(false));
        _translate = Add(_world, "平移", () => _wb.SetG07TranslateMode(true));
        _rotate = Add(_world, "旋转", () => _wb.SetG07GizmoMode(GeoGizmoMode.Rotate));
        _scale = Add(_world, "缩放", () => _wb.SetG07GizmoMode(GeoGizmoMode.Scale));
        _ground = Add(_world, "贴地移动", _wb.ToggleG07GroundTranslation);
        AddUnavailable(_world, "编组"); Divide(_world);
        _worldGrid = Add(_world, "网格", () => _wb.SetWorldGridEnabled(!_wb.WorldGridEnabled));
        _sky = Add(_world, "天空", () => _wb.SetSkyEnabled(!_wb.SkyEnabled));
    }

    private void BuildSimulation(SimulationMenu simulation)
    {
        BuildSimulationTimeControls(simulation);
    }

    private void BuildTools() => AddUnavailable(_tools, "XYLab", "渲染", "性能", "诊断", "设置");

    private void RefreshWorkspaces()
    {
        bool edit = !_wb.IsSimulating, geo = _wb.IsGeoTerrainPreview && edit;
        _select.IsEnabled = _translate.IsEnabled = _rotate.IsEnabled = _scale.IsEnabled = edit;
        _ground.IsEnabled = geo && _wb.G07TranslateMode;
        Paint(_select, edit && _wb.G07GizmoMode == GeoGizmoMode.Select);
        Paint(_translate, edit && _wb.G07TranslateMode);
        Paint(_rotate, edit && _wb.G07GizmoMode == GeoGizmoMode.Rotate);
        Paint(_scale, edit && _wb.G07GizmoMode == GeoGizmoMode.Scale);
        _openScene.IsEnabled = _saveScene.IsEnabled = edit;
        RefreshSimulationTimeControls();
        Paint(_worldGrid, _wb.WorldGridEnabled); Paint(_sky, _wb.SkyEnabled);
        RefreshProjectButtons();
    }
}
```

### 09 REPLACE src/XuanYu.Editor.UI/Top/Simulation/Toolbar/TopToolRow.SimulationTime.cs

源码行数：63；安装 SHA256：`c90229a0e8eca401f5b93ee94dcb091baefeefa6ed72cd79c7d6138deb43acb5`。
功能与变更：模拟工具栏状态与接线；所有页面共享原 SimulationMenu，暂停/恢复/停止/单步及倍速不改时间语义。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 63 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 09 src/XuanYu.Editor.UI/Top/Simulation/Toolbar/TopToolRow.SimulationTime.cs
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    private Button _pauseSimulation = null!, _resumeSimulation = null!, _stepSimulation = null!;
    private readonly ComboBox _simulationSpeed = new()
    {
        MinWidth = 72, Height = 28, Focusable = false,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly TextBlock _simulationTime = new()
    {
        FontSize = 12, Foreground = EditorTheme.TextMain,
        VerticalAlignment = VerticalAlignment.Center
    };

    private void BuildSimulationTimeControls(SimulationMenu simulation)
    {
        _start = Add(_globalSimulation, "开始", simulation.Start);
        _pauseSimulation = Add(_globalSimulation, "暂停", simulation.TogglePause);
        ConfigureCompactTool(_pauseSimulation, "暂停", "M5 2V14 M11 2V14", toolbar: true);
        _resumeSimulation = Add(_globalSimulation, "恢复", simulation.TogglePause);
        ConfigureCompactTool(_resumeSimulation, "恢复", "M4 2L13 8L4 14Z", toolbar: true);
        _stop = Add(_globalSimulation, "停止", simulation.Stop);
        _stepSimulation = Add(_globalSimulation, "单步", simulation.Step);
        ConfigureCompactTool(_stepSimulation, "单步", "M3 2L11 8L3 14Z M13 2V14", toolbar: true);
        _simulationSpeed.ItemsSource = SimulationMenu.SpeedOptions.Select(value => $"{value}×").ToArray();
        ToolTip.SetTip(_simulationSpeed, "模拟倍速");
        _simulationSpeed.SelectionChanged += (_, _) =>
        {
            int index = _simulationSpeed.SelectedIndex;
            if (!_wb.IsSimulating || index < 0) return;
            decimal value = SimulationMenu.SpeedOptions[index];
            if (_wb.Simulation.Speed != value) simulation.SetSpeed(value);
        };
        _globalSimulation.Children.Add(_simulationSpeed);
        _globalSimulation.Children.Add(_simulationTime);
        RefreshSimulationTimeControls();
    }

    private void RefreshSimulationTimeControls()
    {
        var session = _wb.Simulation;
        bool running = session.IsRunning, paused = running && session.IsPaused;
        bool ready = !_wb.RequireProjectForWorkspace || _wb.Project.Current is not null;
        _start.IsVisible = !paused;
        _start.IsEnabled = ready && !running;
        _resumeSimulation.IsVisible = paused;
        _pauseSimulation.IsEnabled = running && !paused;
        _stop.IsEnabled = running;
        _stepSimulation.IsEnabled = paused;
        _simulationSpeed.IsVisible = _simulationTime.IsVisible = running;
        int index = Array.IndexOf(SimulationMenu.SpeedOptions, session.Speed);
        if (_simulationSpeed.SelectedIndex != index) _simulationSpeed.SelectedIndex = index;
        long seconds = session.TickCount / session.TickRate;
        _simulationTime.Text = $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}  ·  Tick {session.TickCount}";
        ToolTip.SetTip(_simulationTime, $"模拟时间：{session.ElapsedSeconds:0.00} s");
    }
}
```

### 10 REPLACE src/XuanYu.Editor.UI/Top/Zoc/TopToolRow.Zoc.cs

源码行数：32；安装 SHA256：`9b3192d262f69455646bcf84991869f1c3a2caf06fbaeae6596f1f6b593493c9`。
功能与变更：控制域入口从工具栏迁移到视图；原槽和显示命令完整保留，运行态仅可显示。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 32 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 10 src/XuanYu.Editor.UI/Top/Zoc/TopToolRow.Zoc.cs
using Avalonia.Controls;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    internal static MenuItem CreateZocMenu(Workbench wb)
    {
        var toggle = Item("显示控制域", wb.ToggleZoc);
        var first = Item("绑定 / 解除 A 槽（蓝）", () => wb.AssignSelectedZoc(false));
        var second = Item("绑定 / 解除 B 槽（红）", () => wb.AssignSelectedZoc(true));
        var clear = Item("清除显示槽", wb.ClearZocSlots);
        var menu = new MenuItem { Header = "控制域", ItemsSource = new[] { toggle, first, second, clear } };
        void Refresh()
        {
            menu.IsVisible = wb.ZocPage;
            toggle.Header = wb.Zoc.Enabled ? "隐藏控制域" : "显示控制域";
            first.IsEnabled = second.IsEnabled = !wb.IsSimulating && wb.Scene.SelectedId is not null;
            clear.IsEnabled = !wb.IsSimulating;
        }
        wb.Changed += Refresh; Refresh();
        return menu;
    }

    private static MenuItem Item(string label, Action action)
    {
        var item = new MenuItem { Header = label };
        item.Click += (_, _) => action();
        return item;
    }
}
```

### 11 REPLACE src/XuanYu.Editor.UI/Top/Project/TopToolRow.ProjectGraphics.cs

源码行数：41；安装 SHA256：`d9aa217735ae82fd9a840a72c9820441a6343bd40954d09eb66c81582dfbf6cc`。
功能与变更：项目专业导航保留，移除重复 XYV 新建与导入；通用项目资源操作不动。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 41 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 11 src/XuanYu.Editor.UI/Top/Project/TopToolRow.ProjectGraphics.cs
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    internal void BindProjectGraphics(Action<int> navigate)
    {
        var brand = ToolBrandIcon.Row("XYA 资产管理");
        brand.Margin = new Thickness(0, 0, 8, 0);
        var selector = CreateProfessionalSelector(1);
        selector.SelectionChanged += (_, _) =>
        {
            int mode = selector.SelectedIndex;
            if (mode < 0 || mode == 1) return;
            selector.SelectedIndex = 1;
            navigate(mode);
        };
        _project.Children.Insert(0, brand);
        _project.Children.Insert(1, selector);
        void Refresh()
        {
            bool open = _wb.Project.Current is not null;
            brand.IsVisible = !open; selector.IsVisible = open;
        }
        _wb.Project.Changed += Refresh;
        Refresh();
    }

    internal static ComboBox CreateProfessionalSelector(int selectedIndex)
    {
        var selector = new ComboBox { MinWidth = 164, Height = EditorControlStyles.Height,
            ItemsSource = new[] { "XYV 矢量动画", "XYA 资产管理", "XYS 实体编辑", "XYL 数学实验", "XYR 机制编程" },
            SelectedIndex = selectedIndex };
        selector.ItemTemplate = new FuncDataTemplate<string>((name, _) => ToolBrandIcon.Row(name ?? ""));
        ToolTip.SetTip(selector, "切换专业工具");
        return selector;
    }
}
```

### 12 REPLACE src/XuanYu.Editor.UI/Project/WorkspaceCenter/EditorWindow.ProjectCenter.cs

源码行数：58；安装 SHA256：`0e27e5622ca2bac4b5a18f1d82c5da45d7d8d58909a1b10b68f53ad3120d930a`。
功能与变更：项目中心接线；不再从项目顶部直接创建 XYV 资源，保留已实现的专业导航与检查器。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 58 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 12 src/XuanYu.Editor.UI/Project/WorkspaceCenter/EditorWindow.ProjectCenter.cs
using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private Control BuildProjectCenter(Control viewport)
    {
        _topBar.BindProject(_leftPanel.ProjectPanel);
        _topBar.BindProjectGraphics(NavigateProfessionalTool);
        var center = new ProjectWorkspaceCenter(_wb, _leftPanel.ProjectPanel);
        var host = new Grid { Children = { viewport, center } };
        void Refresh()
        {
            bool isProject = _wb.CurrentId == PageId.Project;
            center.IsVisible = isProject;
            viewport.IsVisible = !isProject;
        }
        _wb.Changed += Refresh;
        Refresh();
        return host;
    }

    private void NavigateProfessionalTool(int mode)
    {
        if (mode == 1)
        {
            if (_wb.CurrentId != PageId.Project) _wb.Log.Write("[XYA/导航] 切换至项目工作域。");
            _wb.SwitchTo(PageId.Project); return;
        }
        if (mode == 2) { OpenWorldEntityView(); return; }
        if (mode == 3) { OpenSimulationLabView(); return; }
        if (mode == 4) { OpenWorkflowView(); return; }
        _wb.SwitchTo(PageId.Tools);
        _xyv.SelectToolWorkspace(mode);
    }

    internal LeftProjectPanel ProjectCommands => _leftPanel.ProjectPanel;

    private ProjectWorkspaceInspector _projectInspector = null!;
    private Control BuildProjectRight()
    {
        _projectInspector = new ProjectWorkspaceInspector(_wb, ProjectCommands);
        var host = new Grid { Children = { _rightHost, _projectInspector } };
        RefreshResourceInspector(); return host;
    }

    private void RefreshResourceInspector()
    {
        bool resources = _wb.CurrentId == PageId.Project ||
            (_wb.CurrentId != PageId.Tools && _wb.Project.Current is not null && _resourceInspectorActive);
        _projectInspector.IsVisible = resources;
        _rightHost.Opacity = resources ? 0 : 1;
        _rightHost.IsHitTestVisible = !resources;
    }
}
```

### 13 REPLACE src/XuanYu.Editor.UI/Viewport/Integration/Vector/Shell/Workspace/XyvPanel.Toolbar.cs

源码行数：52；安装 SHA256：`c3bfa2b74d869f2daf7269f921b08a1c74cce303229e49dcbf4775f3d5e8d3cd`。
功能与变更：XYV 专业新增入口；复用已有 CreateSymbolPage，元素与组合在同一专业工具栏，保留普通新建。
SRP 审查：该文件只承担上述 UI 装配、状态呈现或现有业务入口接线；不实现资产、数学、时间、渲染业务。静态行数 52 ≤ 100；目录限制按采集记录核对，最终以治理为准。

```text
XYPASTE 13 src/XuanYu.Editor.UI/Viewport/Integration/Vector/Shell/Workspace/XyvPanel.Toolbar.cs
using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Button _snapButton = new();
    private bool _snapAnimation;
    private void BuildToolbar(Panel bar)
    {
        Button Tool(string label, string path, Action action)
        {
            var button = new Button(); ConfigureTopButton(button, label, path);
            button.Click += (_, _) => Run(action); bar.Children.Add(button); return button;
        }
        Tool("新建", "M3 1 H10 L14 5 V15 H3 Z M8 6 V12 M5 9 H11", AddBlankPage);
        Tool("新建元素", "M2 2H14V14H2Z M8 5V11 M5 8H11",
            () => CreateSymbolPage(XuanYu.Editor.Xyv.SymbolDocumentKind.Primitive, XuanYu.Editor.Xyv.VectorAssetLibrary.Elements));
        Tool("新建组合", "M2 2 H10 V10 H2 Z M6 6 H14 V14 H6 Z",
            ()=>CreateSymbolPage(XuanYu.Editor.Xyv.SymbolDocumentKind.Composite, XuanYu.Editor.Xyv.VectorAssetLibrary.Composites));
        var open = new Button(); ConfigureTopButton(open, "打开 SVG", "M1 4 H6 L8 6 H15 L12 14 H1 Z M1 4 V2 H7 L9 4 H14 V6");
        open.Click += async (_, _) => await OpenAsync(); bar.Children.Add(open);
        ConfigureTopButton(_exportAsset, "导出资产 / 另存为", "M2 6 V14 H14 V6 M8 1 V11 M4 5 L8 1 12 5");
        _exportAsset.Click += (_, _) => Run(ShowExport); bar.Children.Add(_exportAsset);
        Tool("保存资产", "M2 2 H12 L14 4 V14 H2 Z M5 2 V6 H11 V2 M5 14 V9 H11 V14", SaveManagedAsset);
        ConfigureTopButton(_undo, "撤销", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13");
        ConfigureTopButton(_redo, "重做", "M10 2 L15 7 10 12 M15 7 H6 Q1 7 1 13");
        _undo.Click += (_, _) => RunHistory(false); _redo.Click += (_, _) => RunHistory(true);
        bar.Children.Add(_undo); bar.Children.Add(_redo);
        var grid = new Button(); ConfigureTopButton(grid, "网格", "M2 2 H14 V14 H2 Z M6 2 V14 M10 2 V14 M2 6 H14 M2 10 H14");
        grid.Click += (_, _) => { _canvas.ToggleGrid(); TopToolRow.Paint(grid, _canvas.ShowGrid); };
        bar.Children.Add(grid); TopToolRow.Paint(grid, _canvas.ShowGrid);
        ConfigureTopButton(_snapButton, "吸附", "M2 2 V10 Q2 15 8 15 Q14 15 14 10 V2 H10 V10 Q10 11 8 11 Q6 11 6 10 V2 Z M2 5 H6 M10 5 H14");
        _snapButton.Click += (_, _) =>
        {
            if (_animationMode) _snapAnimation = !_snapAnimation; else _canvas.SnapEnabled = !_canvas.SnapEnabled;
            RefreshTopSnap();
        };
        bar.Children.Add(_snapButton);
        Tool("编组", "M2 2 H10 V10 H2 Z M6 6 H14 V14 H6 Z", GroupSelected);
    }
    private void RefreshTopSnap()
    {
        _animationTracks.SnapSeconds = _curveView.SnapSeconds = _snapAnimation;
        TopToolRow.Paint(_snapButton, _animationMode ? _snapAnimation : _canvas.SnapEnabled);
        ToolTip.SetTip(_snapButton, _animationMode ? "时间刻度与关键帧吸附（Shift 临时吸附）" : "吸附可见网格；10 DIP 内优先真实顶点。蓝色：网格；绿色：顶点。");
    }
    private static void ConfigureTopButton(Button button, string label, string path)
    {
        TopToolRow.ConfigureCompactTool(button, label, path, toolbar: true);
    }
}
```

## 5. 验收（L2 模块验收）

理由：本批变更公共顶部接线及操作到达性，超出单纯图标/颜色调整，采用 L2；全工程收官再做 L3。XYT 按 13 文件实际路径路由，预期覆盖既有 Editor UI 关联 World/Render/Integration CPU 定向测试；参考 1490 PASS，最终以真实路由和报告为准，不固定伪造测试数。不主动打开 GPU/HGT 已清退专项。治理预期 0 违规，新增 1 文件，源码预计 2356；Release 0W0E，全部实际执行的测试零失败。实际 Editor Release 和 run UI DLL 哈希相同。人工 GUI 通过后才能声明本批通过。

### GUI 实测清单（全部 NOT RUN）

- 根 run.bat 启动；Windows / Linux 原生 resize、拖动空白、双击最大化、窗口还原、最小化、关闭及既有关闭保存/取消；1100、1280 宽和高 DPI、浅/深色；不可出现第三行、重叠或不可触达。
- 五个菜单及五域可见；项目未打开时运行禁用、世界/地形/模拟仍遵循 Workbench 拦截；Alt+1～5；文本与数值输入不误触。新建项目快捷键、打开最近项目、关闭保护确认。
- 文件 → 地形数据逐项走真实选择器及保存，在保护好的测试项目操作；旧地图顶级菜单消失；SVG 专用导入仍保留元素规则。
- 世界场景树右键四类创建仍可执行；选择/平移/旋转/缩放/贴地/网格/天空与场景保存不退化；控制域视图全部四项及运行态禁止改槽。
- 各工作域、XYS/XYL/XYR 专业子视图的全局模拟工具可见；开始/停止/暂停/恢复/单步和倍速实际推进正确；时间轴、种子、追踪、目标推进保持可达，禁止热更新；无项目禁止启动。
- XYV 普通新建、元素、组合、导入、保存和绘制正常；B02 图标、控件与自动保存不回退。地形原编辑工具与历史不变。小窗口专业工具滚动能访问全部操作。

### 交付审查

- 已逐文件取得采集源码、唯一编号、类型、完整内容、实际计算行数与规范化 SHA256；未修改工作树或测试架构。缺本机实测，所有编译、治理、测试、GUI 为 NOT RUN。静态核对不等于 PASS。
- 本机仅把此 Markdown 放于仓库根目录（不在 C 盘中转）。先确认 PowerShell 原生 Parser：本文件末尾唯一验收围栏已完整提取计算 SHA256，但当前环境没有 pwsh/powershell，无法执行 Parser。须先在本机提取同一围栏，调用 Parser.ParseInput，记录版本、零错误与 SHA256；在语法通过前不得安装。可由本机 PowerShell 解析并执行同一末尾代码作安装前防护；首次运行仅核对旧源码，不写入任何生产文件。安装使用 XY Paste；安装后再次执行同一段进行验收。若工作树哈希不符立即停，不得覆盖。验收不进行任何自动提交。
- XYT Runner 原有 artifacts/XYT 及临时目录调度保持原样；不写工程临时文件至 C 盘，不新增测试工具。原有应用个人配置路径不重构。
- Parser 版本：未取得；错误数：未取得；最终 PowerShell 围栏文本 SHA256（UTF8 LF，无尾换行）：`fe4320b3d368a35a6ce9aafc67b17c93048fedbaf974d412600244b56e4fcbff`；状态 **BLOCKED / NOT RUN**。

## 6. PowerShell 验收（唯一围栏）

```powershell
& {
    $ErrorActionPreference = 'Stop'
    Set-Location -LiteralPath 'E:\MyDoc\project-VSCode\XuanYuEngine'
    $root = (Get-Location).Path
    $doc = Join-Path $root 'XYE-UI-RES-01-B03-F01-XYP.md'
    $head = git rev-parse --verify HEAD
    if ($LASTEXITCODE -ne 0 -or $head -ne '44dfb3af2afed40df23c54eacb6ba96c4a0f8fe6') { throw 'HEAD mismatch' }
    $branch = git branch --show-current
    if ($LASTEXITCODE -ne 0 -or $branch -ne 'E6') { throw 'Branch mismatch' }
    function Get-NormalizedHash([string]$value) {
        $sha = [Security.Cryptography.SHA256]::Create()
        try {
            $bytes = [Text.Encoding]::UTF8.GetBytes($value.Replace("`r`n", "`n").Trim())
            [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-', '').ToLowerInvariant()
        } finally { $sha.Dispose() }
    }
    $markdown = [IO.File]::ReadAllText($doc).Replace("`r`n", "`n")
    $blocks = [regex]::Matches($markdown, '(?ms)^\x60{3}powershell\n(.*?)\n\x60{3}$')
    if ($blocks.Count -ne 1) { throw 'Expected exactly one complete PowerShell block' }
    $scriptText = $blocks[0].Groups[1].Value
    $tokens = $null; $parseErrors = $null
    $null = [System.Management.Automation.Language.Parser]::ParseInput($scriptText, [ref]$tokens, [ref]$parseErrors)
    $parserHash = Get-NormalizedHash $scriptText
    Write-Host "Parser version=$($PSVersionTable.PSVersion) errors=$($parseErrors.Count) SHA256=$parserHash"
    if ($parseErrors.Count -ne 0) { $parseErrors | Out-Host; throw 'Parser FAILED' }
    $before = @{
        'src/XuanYu.Editor.UI/Top/Navigation/TopBar.cs' = 'd5d563c94c150a5dcadfa4c910906e39662b546705bd5f9a60bda6fe1c962546'
        'src/XuanYu.Editor.UI/Top/Navigation/TopWindowChrome.cs' = 'ABSENT'
        'src/XuanYu.Editor.UI/Shell/Window/EditorWindow.cs' = '0230cc4e7a702ae0074a9365723f08a822dd9e7307cf57da32f2a7fbff45e914'
        'src/XuanYu.Editor.UI/Top/Navigation/TopMenuBar.cs' = '6ec8a683afd752e3ad3ea1feaff31eafa810d41005ed52e03f660435979d6795'
        'src/XuanYu.Editor.UI/Top/Persistence/SceneFileMenu.cs' = '3e56bfecb49f32219074cdab7c18aaf53075ad418b97f213e6cb99ebc83e8553'
        'src/XuanYu.Editor.UI/Top/Navigation/TopPageTabs.cs' = '3c254514e9717aedabef4d91a13c304b2870e4c848c7e2d8286870c7abc17795'
        'src/XuanYu.Editor.UI/Top/Tools/TopToolRow.cs' = 'a870b58398a43ed99f838dd605d753d26fb9821a65e20969b1d46334a02546e1'
        'src/XuanYu.Editor.UI/Top/Tools/TopToolRow.Workspaces.cs' = 'b990bed888f8d0511aeaf50f50379dbfb36902c7286d95a2b3a44f386567bbdf'
        'src/XuanYu.Editor.UI/Top/Simulation/Toolbar/TopToolRow.SimulationTime.cs' = 'c842524ae4a129b1b4fed584539057fce9f81b3c1d25c168cd4c28fe6a44324e'
        'src/XuanYu.Editor.UI/Top/Zoc/TopToolRow.Zoc.cs' = '97be74029b14cd092da073a8de7b062ce9421a5c4da432218c6973c104250559'
        'src/XuanYu.Editor.UI/Top/Project/TopToolRow.ProjectGraphics.cs' = '90a83f3b3b8f77526fc61d57ea807da68aa504ef6066d64f789199a77722b47c'
        'src/XuanYu.Editor.UI/Project/WorkspaceCenter/EditorWindow.ProjectCenter.cs' = '0adb281cf2e1d89c2e53287aac9bf90175b0023d3edcc2a5ab5355dcf549044d'
        'src/XuanYu.Editor.UI/Viewport/Integration/Vector/Shell/Workspace/XyvPanel.Toolbar.cs' = '5cc21128e604ee9a392ecd0404d680ece28504723d6fb0caf76035e86c8cab8f'
    }
    $expected = @{
        'src/XuanYu.Editor.UI/Top/Navigation/TopBar.cs' = 'cab21a309d123f61332b263e78c530af6ae43135382ef763937d7837ce89347e'
        'src/XuanYu.Editor.UI/Top/Navigation/TopWindowChrome.cs' = '8ef043c898d872ca57cf550a139590287b0f65a6384c2ef61500e267a69bb5ed'
        'src/XuanYu.Editor.UI/Shell/Window/EditorWindow.cs' = 'e4ce4c35ce3c1a2699c2d2e10616dfc7370e8bac40af3f37f9f5f92b537b9f19'
        'src/XuanYu.Editor.UI/Top/Navigation/TopMenuBar.cs' = '309fa225961ead76b3d863884f1bc81e10c1a3855d41194ce0176931313e25a5'
        'src/XuanYu.Editor.UI/Top/Persistence/SceneFileMenu.cs' = 'f991abaed17412088166cac2bef59122386eb0e66cf42d8870658eed1b6adcb4'
        'src/XuanYu.Editor.UI/Top/Navigation/TopPageTabs.cs' = 'e4e2c6370e81cacbd27ad86b646ed4e0dec94a7dd6161ce57c823ca441c60573'
        'src/XuanYu.Editor.UI/Top/Tools/TopToolRow.cs' = '145a4c7c0f2a6ed0bd6917284e0b1905c08f98a3c7cc825db11b88d2b783861d'
        'src/XuanYu.Editor.UI/Top/Tools/TopToolRow.Workspaces.cs' = '07ca0294bf973dcb473428da0a6f1dd13f736f7801d3c58a2d205b469ae81ae9'
        'src/XuanYu.Editor.UI/Top/Simulation/Toolbar/TopToolRow.SimulationTime.cs' = 'c90229a0e8eca401f5b93ee94dcb091baefeefa6ed72cd79c7d6138deb43acb5'
        'src/XuanYu.Editor.UI/Top/Zoc/TopToolRow.Zoc.cs' = '9b3192d262f69455646bcf84991869f1c3a2caf06fbaeae6596f1f6b593493c9'
        'src/XuanYu.Editor.UI/Top/Project/TopToolRow.ProjectGraphics.cs' = 'd9aa217735ae82fd9a840a72c9820441a6343bd40954d09eb66c81582dfbf6cc'
        'src/XuanYu.Editor.UI/Project/WorkspaceCenter/EditorWindow.ProjectCenter.cs' = '0e27e5622ca2bac4b5a18f1d82c5da45d7d8d58909a1b10b68f53ad3120d930a'
        'src/XuanYu.Editor.UI/Viewport/Integration/Vector/Shell/Workspace/XyvPanel.Toolbar.cs' = 'c3bfa2b74d869f2daf7269f921b08a1c74cce303229e49dcbf4775f3d5e8d3cd'
    }
    $oldCount = 0; $newCount = 0
    foreach ($path in $expected.Keys) {
        $full = Join-Path $root $path
        $actual = if (Test-Path -LiteralPath $full -PathType Leaf) {
            Get-NormalizedHash ([IO.File]::ReadAllText($full))
        } elseif (!(Test-Path -LiteralPath $full)) { 'ABSENT' } else { throw "Not a source file: $path" }
        if ($actual -eq $before[$path]) { $oldCount++ }
        elseif ($actual -eq $expected[$path]) { $newCount++ }
        else { throw "Unexpected working-tree content: $path" }
    }
    if ($oldCount -eq $expected.Count) {
        Write-Host '[PASS] Parser and pre-install source guards; verify printed SHA256 against document.'
        Write-Host 'STOP: no source written. Install only these XYPASTE blocks after parser clearance; then rerun.'
        return
    }
    if ($newCount -ne $expected.Count) { throw 'Mixed old/new installation: stop, do not reset the worktree.' }
    Write-Host '[PASS] Installed source hashes'
    & .\XYT\Governance\Engine\Run.ps1 -Root $root -Mode Full
    if ($LASTEXITCODE -ne 0) { throw "Governance failed: $LASTEXITCODE" }
    . (Join-Path $root 'XYT/Routing/Planning/xyt-routes.ps1')
    $changes = [pscustomobject]@{
        Base = [string]$head; Head = [string]$head
        Files = @($expected.Keys | Sort-Object); Deleted = @()
    }
    $plan = Get-XytPlan -Changes $changes
    $plan | ConvertTo-Json -Depth 8 | Out-Host
    if ($plan.Status -ne 'READY' -or $plan.SelfTestRequired) { throw 'Scoped plan not ready' }
    . (Join-Path $root 'XYT/Execution/Runner/xyt-run.ps1')
    $result = Invoke-XytExecution -Root $root -Plan $plan
    $result | ConvertTo-Json -Depth 8 | Out-Host
    if ($result.Status -ne 'PASS' -or $result.BuildExitCode -ne 0) { throw "XYT: $($result.Status) $($result.Reason)" }
    if (@($result.Jobs | Where-Object { $_.Status -ne 'PASS' }).Count -ne 0) { throw 'Unverified test job' }
    $build = Invoke-XytDotnet @('build', 'src/XuanYu.Editor/XuanYu.Editor.csproj', '-c', 'Release', '-warnaserror', '--disable-build-servers') (Join-Path $result.Directory 'editor-build.log')
    if ($build -ne 0) { throw "Editor build failed: $build" }
    $ui = Join-Path $root 'src/XuanYu.Editor.UI/bin/Release/net10.0/XuanYu.Editor.UI.dll'
    $run = Join-Path $root 'src/XuanYu.Editor/bin/Release/net10.0/XuanYu.Editor.UI.dll'
    if ((Get-FileHash -LiteralPath $ui).Hash -ne (Get-FileHash -LiteralPath $run).Hash) { throw 'run DLL mismatch' }
    Write-Host '[PASS] F01 source guards, governance, routed XYT, Editor Release, run DLL sync'
    git status --short
    if ($LASTEXITCODE -ne 0) { throw 'git status failed' }
    Write-Host 'GUI NOT RUN: use repository run.bat for manual acceptance.'
}
```
