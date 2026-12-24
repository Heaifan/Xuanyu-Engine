# XYUI-B02-F06-01-C｜专业 UI 深层调用链审计

- 日期：2026-12-25
- 分支：XYUI
- 审计基线：`d51ec171bc4109ce04f42cdc4fb529a1de2a4d23`
- 性质：只读源码深审；不修改生产代码、不新建组件。
- 状态：第二轮代表性专业实现已读取；问题均按证据强度分类，不将语义色或专用绘制误报为重复组件。

## 1. XYL｜模型节点、实验图表、表格与调色板

已读取：
- `Design/Models/Graph/XylPanel.ModelNodeCards.cs`
- `Experiments/Graph/Cards/XylExperimentPanel.NodeCards.cs`
- `Experiments/Graph/Palette/XylExperimentPalette.cs`
- `Experiments/Analysis/Controls/XylExperimentPanel.AnalysisTable.cs`
- `Experiments/Analysis/Charts/XylExperimentPanel.AnalysisCharts.cs`

确认：
- 模型节点卡片显式使用 `EditorControlStyles` 与 `EditorTheme`，节点本体仍由专业 Border/PortRow 结构组合。
- 实验节点卡片显式使用 `EditorControlStyles`，节点交互和端口连接保持专业实现。
- 统计表/图表属于实验数据呈现；图表绘制/分析布局不能简单替换成通用表格控件。
- `XylExperimentPalette` 存在固定浅色对象/模型/实验背景、边框、斑马纹、网格线与状态色，当前文件没有主题切换入口。

待确认候选（不直接判定缺陷）：固定浅色调色板是否只用于图表/节点类别识别，还是在深色主题下也承担大面积表面背景。如果后者会造成深色主题视觉不一致，应将语义类别色与主题表面色分离；若仅用于类别图例/数据编码则保留。

## 2. XYR｜节点与积木专业视觉

已读取：
- `Workspace/Presentation/XyrWorkflowPanel.Palette.cs`
- `Workspace/Presentation/XyrWorkflowPanel.Visuals.cs`

确认：
- 工具/积木按钮通过 `EditorToolStyles.Configure` 统一基础交互外观。
- 调色板布局使用 `EditorContainerLayout`、`EditorTheme`。
- 节点类别使用变量、分支、输出、模型、时间事件等语义色；Geometry 图标由专业实现绘制。
- `WorkflowRowBorder` 是固定颜色，但节点类别色和连线色属于 XYR 语义编码，不应机械迁移为普通控件主题色。

待确认候选：深色主题下类别色、行边框的对比度与可读性；需要 GUI 或实际主题色对照证据后再决定是否调整。暂不列为重复实现。

## 3. XYV｜图层、曲线、关键帧与数值检查器

已读取：
- `Shell/LayerManagement/List/XyvLayerList.Rows.cs`
- `Motion/Curves/View/XyvCurveView.Render.cs`
- `Motion/TimelineTree/XyvTimelineView.Tree.cs`
- `Editing/Inspector/XyvPanel.NumericInspector.cs`

确认：
- 图层行操作按钮调用 `TopToolRow.StyleButton`（转入 `EditorToolStyles`），并调用 `EditorGhostButtonStyle.Apply`；按钮并非另起独立样式体系。
- 曲线与关键帧树使用专用绘制/模型结构；曲线颜色属于多通道数据编码，保留专业绘制。
- 数值检查器通过 `EditorNumericInput`、`EditorNumericSteps`、`RightRepresentationEditor` 复用公共数值编辑与检查器布局。
- XYV 数值编辑器的特殊键盘/拖动/提交行为是公共数值输入机制的专业调用，不应另建控件。

结论：当前代表入口没有证据证明 XYV 另立通用按钮/数值输入体系。

## 4. World / Terrain / Map

已读取：
- `Left/Simulation/RuntimeEntityTree.cs`
- `Viewport/Terrain/Editing/TerrainWorkspaceToolbar.Layout.cs`
- `Right/Terrain/RightTerrainInspector.Rows.cs`

确认：
- 运行态实体树通过 `EditorNativeTreeLayout.Apply` 复用公共树行布局；实体层级、展开恢复、搜索和选择是业务逻辑。
- 地形工具按钮通过 `EditorToolStyles` 创建/绘制；工具分组和图标路径为专业定义。
- 地形检查器分组标题使用 `EditorInspectorStyles.Heading`，数据行使用 `EditorInspectorRows.Create`。
- 地图视口/地形画布仍属专用绘制；当前样本未发现用普通控件替代它们的合理性。

## 5. Simulation

已读取：
- `Top/Simulation/SimulationMenu.Items.cs`
- `Left/Simulation/RuntimeEntityTree.cs`
- `Viewport/Integration/Workspace/Simulation/SimulationTimelinePanel.cs`（前批）

确认：
- 模拟菜单由 Avalonia `MenuItem` 组成，业务文件未显式设置颜色/模板；不能据此认定未接入，需核对 Avalonia 默认主题与应用级 MenuItem 样式。
- 运行态实体树明确调用 `EditorControlStyles.FontSize` 与 `EditorNativeTreeLayout.Apply`。
- 时间轴按钮/Chrome 已复用公共 `EditorTimelineChrome`。

待确认候选：MenuItem 在深浅主题下的背景、文字、悬停和禁用状态是否由应用级主题可靠覆盖。若覆盖由 Avalonia 默认主题提供，则不需另建组件；若无，则考虑补充统一主题样式，而不是业务逐项设置。

## 6. 本轮问题分类

| 项目 | 分类 | 当前结论 |
|---|---|---|
| XYL XylExperimentPalette 固定浅色表面色 | 待确认主题兼容性 | 不足以直接判定缺陷 |
| XYR WorkflowRowBorder/类别色 | 专业语义色候选 | 保留语义色，后续核对深色对比度 |
| XYV 图层行按钮 | 已复用 | EditorToolStyles + GhostButtonStyle |
| XYV 曲线/关键帧 | 专业自绘 | 保留，不抽象成普通控件 |
| XYV 数值检查器 | 已复用 | EditorNumericInput / RightRepresentationEditor |
| World 运行态树 | 已复用 | EditorNativeTreeLayout |
| Terrain 工具/检查器 | 已复用 | EditorToolStyles / InspectorStyles / InspectorRows |
| Simulation MenuItem | 待确认主题覆盖 | 查应用级样式，不按局部缺调用判定 |

## 7. 后续行动

1. 核查 `EditorThemeManager`、`EditorTheme` 与 Avalonia 应用级 MenuItem/MenuFlyout 样式，关闭 Simulation 菜单主题疑点。
2. 核查 `XylExperimentPalette` 在深色主题下的实际使用面，区分类别语义色与表面背景。
3. 核查 XYR 类别色对比度，不因固定语义色直接替换。
4. 沿主窗口工作区注册和地图/地形调用链确认 Map 入口。
5. 汇总已确认统一、专业例外、待确认项；只有证实存在生产通用控件重复实现后才进入 F06-02 施工。

本批不计算全局覆盖率，不进行源码修改，不宣称全专业系统完成验收。
