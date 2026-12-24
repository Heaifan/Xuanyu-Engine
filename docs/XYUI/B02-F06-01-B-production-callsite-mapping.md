# XYUI-B02-F06-01-B｜真实生产调用点与公共组件映射（代表入口抽样）

- 日期：2026-12-25
- 分支：XYUI
- 审计基线：`911ddc307d48837b73dc3bf533b46c0fc94aadd1`
- 本批性质：读取真实生产入口源码，建立第一轮可追溯映射；只读，不改生产源码。
- 状态：代表入口已核实；不是全仓逐行审计，也不构成全局覆盖率结论。

## 1. 审计方法

对各专业系统选择面板入口、工作区入口及代表性检查器/画布/时间轴文件，读取分支源码并核对公共样式调用。区分：
- **公共组件/样式调用**：显式调用 XYUI 的 Editor*Styles、WorkspacePanelHeader、EditorTimelineChrome 等。
- **Avalonia 原生控件受全局样式**：例如 Button、TextBox 由 `EditorControlStyles.Install` 全局安装基础样式；不能因此认为其所有业务状态样式均已统一。
- **专业自绘/交互**：画布、时间轴、世界树等拥有专用绘制或行为，需核查外壳基础样式复用，不强行替换其专业实现。
- **待深审**：只读代表文件不足以判定同一专业系统所有子页面。

## 2. 代表入口映射

| 系统/区域 | 已读取的真实生产入口 | 已见公共 UI 复用 | 专业实现/待核实 |
|---|---|---|---|
| XYS | `Viewport/Integration/Xys/XysPanel.cs`、`Authoring/Editing/XysPanel.Inspector.cs`、`Shell/Workspace/EditorWindow.XysWorkspace.cs` | `WorkspacePanelHeader`、`EditorInspectorStyles`；属性编辑器直接使用 Avalonia TextBox/ComboBox/CheckBox，基础控件样式由全局安装覆盖 | XYS 资源/属性编辑业务是专业逻辑；需继续抽查模板、组件、类型编辑器的局部样式 |
| XYL | `Viewport/Integration/Xyl/XylPanel.cs`、`Design/Objects/XylObjectPanel.cs`、`Experiments/XylExperimentPanel.cs` | `WorkspacePanelHeader`、`EditorInspectorStyles`、`EditorTheme` | 实验分析图表、模型节点、表格和资源浏览器需逐模块确认是否存在自有重复视觉样式 |
| XYR | `Viewport/Integration/Xyr/XyrWorkflowPanel.cs`、`Workspace/Presentation/XyrWorkflowPanel.Layout.cs` | `EditorInspectorStyles`、`EditorContainerLayout`、`EditorTheme` | 积木/节点画布和连线属于专业交互，不应替换为普通按钮/容器；需继续核对节点卡片、调色板及连接器状态 |
| XYV | `Viewport/Integration/Vector/XyvPanel.cs`、`Editing/Canvas/XyvCanvas.cs`、`Motion/Animation/XyvTimelineView.cs` | 面板使用 `WorkspacePanelHeader`、`EditorTheme`；时间轴使用 `EditorTimelineChrome` | Canvas 与 TimelineView 是专用绘制控件；继续审计图层列表、数值检查器、曲线编辑及工具栏是否复用公共基础 |
| World | `Left/Project/Resources/World/LeftProjectPanel.WorldTree.cs`、XYS workspace 世界实体导航入口 | 世界树位于统一 LeftProjectPanel；世界实体工作区通过 `_xyv.GetWorldEntityWorkspace()` 复用 XYS/XYV 工作区接入 | TreeViewItem 行外观受全局样式覆盖范围待确认；实体树的层级/选择逻辑为专业业务 |
| Terrain/Map | `Viewport/Terrain/Editing/TerrainWorkspaceToolbar.cs`、`Right/Terrain/RightTerrainInspector.cs` | `EditorToolStyles`、`EditorControlStyles`、`EditorInspectorStyles`、`EditorContainerStyles`、`EditorTheme` | 地形画笔工具轨道和地图/地形视口是专业布局；仍需追踪地图工作区注册入口及局部工具按钮创建链 |
| Simulation | `Viewport/Integration/Workspace/Simulation/SimulationTimelinePanel.cs`、`Left/Simulation/RuntimeEntityTree.cs`、`Right/Simulation/RightRuntimeInspector.cs` | 时间轴使用 `EditorTimelineChrome`；定位按钮使用 `EditorControlStyles.ApplyButton`；检查器使用共享 Inspector/Theme 样式 | 时间轴绘制与模拟事件/机制轨道属于专业实现；需继续抽查模拟菜单和运行态树的状态模板 |

## 3. 已核实的公共基础

读取 `src/XYUI/XuanYu.UI/Theme/Foundation/EditorControlStyles.cs`：
- `EditorControlStyles.Install(Application)` 为 Avalonia Button、TextBox 安装基础高度、字体、Padding、圆角、边框和对齐样式。
- TextBox 多行及只读状态有专门覆盖。
- Button 的基础颜色资源来自 `EditorButtonPalette`。
读取 `EditorButtonPalette.cs`：
- Palette 的 `Configure(bool dark)` 会切换普通、悬停、按下、禁用、选中、危险等按钮颜色。
这说明原生控件并非全部由业务文件手工设置；后续审计必须区分全局 Style 生效与局部显式样式，避免把“没有在业务文件调用 ApplyButton”误报为未接入。

## 4. 第一轮发现与风险分级

### 已有统一基础（代表入口确认）
- XYS/XYL/XYR/XYV 多个专业入口使用共享主题、工作区标题、检查器或容器样式。
- Terrain Inspector 明确组合公共控件、检查器、容器和主题样式。
- Simulation Timeline 明确复用专用公共时间轴 Chrome 和按钮基础样式。
- World 实体工作区由统一 EditorWindow 导航与 XYV 工作区承载。

### 需要后续深审（当前不判违规）
- XYL 模型节点卡片、实验图表、实验表格、对象/模型/实验属性编辑器。
- XYR 积木节点、连线、调色板和调试树。
- XYV 图层列表、曲线视图、关键帧树、数值检查器和资产库。
- World TreeViewItem 主题状态与 Terrain/Map 工具按钮完整创建链。
- Simulation 运行态实体树、菜单与工具栏状态。
以上项目存在专业绘制/状态需求；只有确认出现可复用通用控件的重复视觉实现后，才登记为整改项。

## 5. 本批结论

本轮代表入口源码已证实 XYUI 公共主题和样式被多个专业系统实际调用，且存在明确的专业自绘边界。当前证据不足以计算全局接入百分比，也不足以宣布各系统已完全统一。下一批应沿上表“需要后续深审”清单继续读取调用链，建立逐组件的证据行与例外分类。
