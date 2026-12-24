# XYUI-B02-F06-02-01｜XYL / XYR 主题表面色适配

- 日期：2026-12-25
- 分支：XYUI
- 施工方式：逐批施工、逐批验收
- 方案决定：复用现有 EditorTheme Token；保留原有类别语义色；不新增专用 Token。
- 本批范围：仅 XYL 实验调色板表面资源与 XYR Workflow 行边框；不修改 Simulation 菜单，不改专业节点/画布/交互逻辑。

## 1. XYL 调色板

文件：`src/XYUI/XuanYu.Editor.UI/Viewport/Integration/Xyl/Experiments/Graph/Palette/XylExperimentPalette.cs`

变更：
- Object / Model / Experiment 的 Accent 保留原有蓝/紫/绿类别语义色。
- Header 改为引用现有 `EditorTheme.PanelHeaderBg`。
- Border 改为引用现有 `EditorTheme.Border`。
- Zebra 改为引用现有 `EditorTheme.TabIdle`。
- GridLine 改为引用现有 `EditorTheme.Border`。
- Error / Warning 状态色保留，不改语义。

这些字段持有的是 EditorTheme 的同一 Brush 实例；`EditorTheme.Configure(bool dark)` 更新现有 Brush 颜色时，XYL 调色板同步变化，不需要重新创建调色板或新增主题 Token。

## 2. XYR Workflow 行边框

文件：`src/XYUI/XuanYu.Editor.UI/Viewport/Integration/Xyr/Workspace/Presentation/XyrWorkflowPanel.Visuals.cs`

变更：
- `WorkflowRowBorder` 从固定浅色 SolidColorBrush 改为引用 `EditorTheme.Border`。
- 变量/分支/输出/时间事件/模型类别色全部保留。
- 行背景、Hover 背景继续使用既有 `EditorTheme.PanelBg` / `EditorTheme.Hover`。

## 3. Simulation 菜单

本批不修改。源码已确认应用级 `EditorMenuStyles.Install`，剩余工作是深浅主题 GUI 状态回归；仅当 GUI 证实缺陷后再做最小修复。

## 4. 影响边界

- 仅修改上述两个文件。
- 不新增公共 Token，不新增组件。
- 不修改 XYS、XYV、World、Terrain、Simulation 的生产 UI。
- 不修改 XYR 节点语义色、XYL 类别 Accent。
- 不修改 F05 已验收成果。

## 5. 本批验收状态

- 源码提交：完成。
- GitHub 回读/差异核对：待本轮验收确认。
- Parser：不适用（C# 源码）。
- Release、5+100/SRP、XYT CPU、run：待本地执行。
- XYL / XYR 深浅主题 GUI：待本地执行。

本文件记录的是源码施工，不把提交成功等同于构建或 GUI 验收通过。
