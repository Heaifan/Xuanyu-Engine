# XYUI-B02-F06-01-D｜主题覆盖、XYL 调色板与 Map/Terrain 入口核查

- 日期：2026-12-25
- 分支：XYUI
- 审计基线：`538f3de104a0ececd808ccbbd8c0f39a531fd2f0`
- 性质：只读源码核查；不修改生产源码。
- 状态：本轮三项遗留疑点完成源码层核实；深色主题视觉仍需 GUI 验收。

## 1. Simulation MenuItem 主题覆盖：源码层已确认

证据：
- `src/XuanYu.Editor/EditorApp.cs` 在应用初始化中调用 `EditorMenuStyles.Install(this)`。
- `src/XYUI/XuanYu.Editor.UI/Theme/Interaction/EditorMenuStyles.cs` 安装应用级 `Menu`、`MenuItem`、`ContextMenu` 样式。
- `Menu` 设置最小高度、字体、背景与前景；`MenuItem` 设置最小高度、字体和 Padding；`ContextMenu` 设置背景、前景、边框、圆角、Padding 和字体。
- `TopMenuBar.Create` 的主菜单显式使用 `EditorTheme.PanelBg` / `EditorTheme.TextMain`。

结论：
- Simulation 的 MenuItem 确实纳入应用级菜单样式体系，不属于完全未接入。
- 但 `EditorMenuStyles` 没有显式为 MenuItem 设置背景/前景及 PointerOver/Pressed 状态资源；当前主要依赖 Menu 的继承及 Avalonia FluentTheme 默认模板。
- 因此源码层可判定“有统一基础样式”，不能仅凭源码证明所有菜单子项的深浅主题、悬停、禁用状态都正确。视觉状态留给 GUI 回归，不新增重复样式。

## 2. XYL 实验调色板：主题适配问题确实存在于局部资源

证据：
- `XylExperimentPalette` 的 Object/Model/Experiment Header、Border、Zebra、GridLine 是固定浅色 Brush。
- `XylExperimentPanel.NodeCards.cs` 使用 Object/Model 的 Header 作为节点标题背景；卡片主体背景使用动态 `EditorTheme.PanelBg`。
- `XylExperimentPanel.AnalysisTable.cs` 使用固定 `GridLine` 作为单元格边线、固定 `Experiment.Header` 作为表头背景；普通行背景使用动态 `EditorTheme.PanelBg`。

结论：
- 不是整个 XYL 面板都固定浅色，主要是类别标题表面、统计表头和网格线固定浅色。
- 这些颜色兼具对象/模型/实验类别编码作用，不能简单全部替换成通用 PanelBg。
- 登记为“主题适配候选”：应把语义 Accent 与主题表面 Header/Border/GridLine 分离；类别身份色保留，表面色随主题变化。是否施工应在统一整改清单中评估，GUI 深色主题验证后定案。

## 3. XYR 语义色与行边框

证据：
- `XyrWorkflowPanel.Visuals.cs` 定义变量、分支、输出、时间事件、模型等语义色。
- `XyrWorkflowPanel.Palette.cs` 使用动态 `EditorTheme.PanelBg` / `EditorTheme.Hover` 作为行背景，但 `WorkflowRowBorder` 为固定浅色边框。
- 指令图标颜色取自语义类别色，文本使用 `EditorTheme`。

结论：
- 语义色应保留，不能把不同类别编码统一成同一个主题色。
- 行背景已经随主题变化，固定行边框在深色模式下可能偏暗/低对比，登记为小范围主题适配候选。
- 不据此认定 XYR 有独立通用按钮体系；Palette 折叠标题使用 `EditorContainerLayout.ConfigureFoldHeader`，工具按钮使用 `EditorToolStyles.Configure`。

## 4. Map / Terrain 工作区入口

证据：
- `PageCatalog.All` 定义五个工作区：Project、World、Terrain、Simulation、Tools；没有独立 Map PageId。
- `EditorApp.OnFrameworkInitializationCompleted` 从 `PageId.Project` 启动 Workbench。
- `LeftWorkspacePanel.SetPage` 明确处理 World、Terrain、Simulation；Terrain 分支创建/刷新 `LeftTerrainPanel`，工作区右侧工具条由 `TerrainWorkspaceToolbar` 组合到 viewport。
- Terrain Toolbar 使用 `ViewportSharedHost` 共享视口叠加能力；当不是共享视口时回退为 Grid 两列布局。
- PageCatalog 的 Terrain 页面说明包含 DEM 导入、地理坐标、分块、LOD 与图层。

结论：
- 当前 Map/Terrain 不是独立顶层 Map 工作区，而是 Terrain 页面承载地形/地图数据编辑，World 页面承载场景实体。
- 不应为了目录或命名独立而新增 Map 顶层工作区；后续若地图编辑能力增长，应从现有 Terrain/World 工作区和路由关系扩展。
- 本批确认的是入口结构与组合方式，不等同于地图所有工具/功能调用点的完整审计。

## 5. F06-01 遗留项总表

| 项目 | 源码证据结论 | 后续处理 |
|---|---|---|
| Simulation MenuItem | 应用级 EditorMenuStyles 已安装；子项状态主要依赖 FluentTheme/继承 | GUI 深浅主题回归；仅在真实缺陷时补状态样式 |
| XYL 类别语义色 | 需要保留 | 不改 Accent 语义色 |
| XYL 固定浅色 Header/GridLine | 已确认固定资源实际用于节点标题与分析表 | 纳入主题适配整改候选 |
| XYR 类别语义色 | 需要保留 | 不改语义编码 |
| XYR WorkflowRowBorder | 固定浅色，背景动态 | 纳入主题适配整改候选 |
| Map/Terrain 入口 | Terrain 页面承载地图/地形相关工作区；无独立 Map PageId | 保持现有路由，不新增顶层入口 |

## 6. F06 总体状态与边界

- F06-01-A：生产 UI 结构普查完成。
- F06-01-B：代表性生产调用点映射完成。
- F06-01-C：专业 UI 深层调用链审计完成。
- F06-01-D：主题覆盖、XYL 调色板、XYR 行边框与 Map/Terrain 入口源码核查完成。
- F06-01 仍不是 736 个文件逐行审计；不提供未经统计的全局覆盖率。
- 当前明确主题适配候选为 XYL 固定浅色表面资源、XYR 固定行边框；Simulation 菜单进入 GUI 回归，不先行新增重复实现。
- 下一阶段建议 F06-02：基于证据建立最小整改清单，优先修复 XYL/XYR 主题表面色适配；随后 F06-03 做 Release、治理、XYT CPU 与 GUI 回归。Gallery 必须等这些工作完成后再启动。
