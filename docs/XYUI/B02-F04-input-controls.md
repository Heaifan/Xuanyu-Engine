# XYUI B02-F04-01｜全局输入控件体系定点审查与设计冻结

- 日期：2026-12-24
- 仓库：Heaifan/Xuanyu-Engine
- 分支：XYUI
- 审查基线：b0497935a8f79f448fc3e009622762004e1236b4
- 范围：输入视觉、数值交互、选择/布尔/范围控件及 XYUI 专业系统接入点
- 状态：设计冻结；尚未开始源码施工

## 1. 冻结结论

采用已批准的 A+B+C+D+E 架构，但以扩展现有体系为原则，不新建平行控件体系，不推翻已有实现，不提前建设 Gallery。

1. 公共样式与可复用输入控件/交互机制归入 `src/XYUI/XuanYu.UI`，只依赖 Avalonia。
2. 专业系统保留业务数据、类型映射、约束、单位、校验策略、提交/撤销事务和业务回调；通过公共控件组合实现，不复制公共视觉与通用手势。
3. 保留现有公共入口名称和兼容调用：`EditorControlStyles`、`EditorSelectionStyles`、`CompactCheckBoxTheme`。不为了命名整齐进行无必要重命名。
4. 现有 Editor.UI 数值字段可保留为专业适配器；公共输入机制不引用 XuanYu.Editor.Core、World 或任何专业系统程序集。
5. 逐项建立生产调用并立即接入所有适用系统；每批同步更新 Source Issue Index。发现范围外问题只登记，不擅自扩大施工。

## 2. 定点审查证据

本次只读取索引命中的源码和规范，不重复扫描 728 个文件。

| 位置 | 现状与证据 | 处理结论 |
|---|---|---|
| `XuanYu.UI/Theme/Foundation/EditorControlStyles.cs` | 已统一 Button、TextBox 基础高度/字体/内边距/圆角/边框及 TextControl 资源；多行 TextBox 有独立覆盖 | 扩展既有入口，不另建 EditorInputStyles |
| `XuanYu.Editor.UI/Theme/Selection/EditorSelectionStyles.cs` | 已有 ComboBox 样式与 ApplyCombo；SelectorHeight 当前为 24 DIP | 与 A/B、C04 的 28 DIP 合同冲突，F04-02 修正 |
| `XuanYu.Editor.UI/Theme/Controls/CompactCheckBoxTheme.cs` | 已有 CheckBox 样式；Fluent 模板方框通过 TemplateApplied 调整为 13×13 | 保留模板适配，归并公共主题入口时不得破坏 |
| `XuanYu.Editor.UI/Theme/Properties/Numeric/EditorNumericInput.cs` | 已组合 TextBox、单位、加减按钮；当前高度 24 DIP，局部设置 Padding 和右对齐 | 迁入公共 UI 后保留包装职责，遵循 28 DIP 标准；保留调用兼容 |
| `XuanYu.Editor.UI/Theme/Properties/Numeric/EditorNumericGesture.cs` | 独立实现拖动、4 DIP 起拖阈值、5 px 步进、Shift/Ctrl 倍率、释放提交及方向键 | 抽取通用手势机制；保留提交回调和撤销事务边界 |
| `XuanYu.Editor.UI/Theme/Properties/Numeric/EditorNumericSteps.cs` | 已支持 Int32/Int64/Float32/Float64 分派；类型映射仍处于 Editor.UI | 保留为专业适配器，底层通用数值运算可调用公共机制 |
| `XuanYu.Editor.UI/Right/Numeric/RightNumberField.*` | 独立实现拖动、方向键、直接编辑、Enter/Esc、scrub 生命周期；支持 `_scrub` 开始/结束通知 | 保留专业字段外观与事务适配；共享阈值/倍率/步进规则，不强行合并不同状态机 |
| `Right/Terrain/Local/RightTerrainInspector.LocalSize.cs`、`Mountain.cs` | 地形宽度/长度/间距带单位 m；随机种子复用 float 输入和 m 单位，但最终仅接受 Int32 | 修复种子整数类型与无单位问题；百分比字段不得继承 m 后缀 |
| `XysPanel.EntryForm.cs` | XYS 资产表单直接构建 TextBox/ComboBox，包含 JSON、类型、单位、min/max、editor 等业务字段 | 业务模型和 JSON 校验留在 XYS；控件视觉/基础输入统一 |
| `XyaPanel.cs` | XY A 资产管理包含搜索 TextBox、类型 ComboBox | 统一公共输入外观，不改变搜索/筛选行为 |
| `XylExperimentPanel.InputValueFields.cs` | XYL 实验输入自行构建数值 TextBox 与布尔 ComboBox | 复用公共数值/布尔入口，保留实验值读取及异常提示语义 |
| `XyrWorkflowPanel.BindingLayout.cs` | XYR 有绑定表达式 TextBox、状态派生与变量/常量/公式判别 | 仅统一编辑器控件视觉；绑定语义、附着/分离监听行为保留 |
| `XyvPanel.NumericInspector.cs` | XYV 变换字段复用 EditorNumericInput，但另有 Enter/Esc/LostFocus 恢复与业务提交 | 统一控件与手势，保留 XYV 的提交/取消事务 |

### 已确认问题

- I-019：地形数值输入包装器固定附加 m，百分比等非长度字段存在单位错配风险。
- I-020：随机种子通过 Float32 / 0.1 步进和 m 单位包装，最终应用却要求 Int32。
- I-022：RightNumberField 与 EditorNumericGesture 存在重复手势实现；相同阈值/倍率不代表状态机与提交语义完全相同。
- 规范冲突：A/B 普通单行输入为 28 DIP；C04 下拉为 28 DIP；当前 ComboBox SelectorHeight 与 EditorNumericInput 包装高度均为 24 DIP。
- 复选框已存在 13×13 glyph 适配；不可仅凭 CheckBox MinHeight 24 将 glyph 尺寸或模板行为重做。

以上是定点审查确认，不代表全量 728 个文件已完成逐项人工输入控件审计。

## 3. 冻结架构

### 3.1 公共层：XuanYu.UI

继续沿用既有公共主题资源，并在本轮按需扩展：

- `EditorControlStyles`：Button、TextBox 基础视觉及状态资源。
- `EditorSelectionStyles`：ComboBox / ComboBoxItem 视觉与尺寸。
- `CompactCheckBoxTheme`：CheckBox 模板 glyph 尺寸及布局适配。
- 公共数值输入包装与通用手势机制：提供控件组合、拖动/方向键识别、倍率与步进事件；不解析专业数据模型，不执行业务提交。
- 其他原生选择、布尔、范围控件：在已有 A–F 入口上扩展，不另起平行样式库。

公共层只依赖 Avalonia；不得引用 XuanYu.Editor.Core、XuanYu.World、XYS/XYA/XYL/XYR/XYV 专业命名空间。

### 3.2 专业适配层：XuanYu.Editor.UI

保留专业差异：

- 数值类型：整数、无符号整数、Float32、Float64。
- 单位及显示格式：m、%、° 等由字段明确传入，不根据控件类型猜测。
- 最小值、最大值、精度、步长、空值和合法性策略。
- Enter 提交、Esc 取消、LostFocus 提交/恢复等既有业务约定。
- 撤销事务、连续拖动 begin/end 通知、模型更新及业务回调。
- XYS JSON、XYL 实验、XYR 表达式、XYV 变换等业务模型与校验。

公共组件不得擅自决定业务提交时机；调用方明确传入提交/取消策略。

### 3.3 输入家族

| 家族 | 基础能力 | 公共化边界 |
|---|---|---|
| Text | 单行、多行、占位、只读、禁用、焦点 | 视觉/基础状态公共；业务文本校验由调用方 |
| Numeric | Int/UInt/Float/Double、步进、拖动、键盘、单位 | 类型与约束显式传入；公共手势不绑定业务事务 |
| Selection | ComboBox、单选、多选、分段选择 | 样式与通用交互公共；候选数据与语义由调用方 |
| Boolean | CheckBox、RadioButton、ToggleSwitch | 统一尺寸、状态和键盘行为；业务绑定由调用方 |
| Range | Slider、Range Slider | 统一轨道/手柄与值交互；范围约束和业务回调由调用方 |
| Composite | 颜色、资产、实体、文件、目录、日期等 | 优先组合已有专业选择器与系统 StorageProvider；不为凑齐控件目录提前重建 |

## 4. 冻结视觉合同

继承 `docs/XYUI/standards.md`，本轮明确以下冲突处理：

- 普通单行 TextBox：28 DIP 高、圆角 4、1 DIP 边框、13 DIP 正文、水平内边距 8 DIP。
- 多行 TextBox：保留多行专用 Padding 与顶部对齐，不强制单行垂直居中。
- NumericInput：主体与标准单行输入对齐为 28 DIP；单位与步进按钮在同一控件组合内垂直居中。若特定紧凑场景需要更低高度，必须由现有规范明确授权，不得局部自行覆盖。
- ComboBox：28 DIP；候选行最小 24 DIP；宽度按内容、边距和箭头占位计算，不设置统一固定宽度。
- CheckBox / RadioButton glyph：13×13 DIP。
- ToggleSwitch：32×16 DIP。
- Slider：轨道 4 DIP、手柄 12 DIP。
- Range Slider：双手柄共享轨道。
- 所有输入控件共享主题颜色、字体、焦点、悬停、禁用与错误反馈；浅色/深色主题只改变界面令牌，不改变数据语义。
- 输入焦点、悬停、禁用、只读、错误、拖动、按下等状态必须明确区分；不以颜色作为唯一状态表达。

## 5. 冻结交互合同

1. 数值字段支持鼠标左右拖动、键盘 Up/Down、Enter 提交、Esc 取消；具体提交/失焦策略由调用方保留既有合同。
2. 拖动起始阈值沿用 4 DIP；Shift 精调倍率 0.1，Ctrl 快调倍率 10。
3. 连续拖动形成一次撤销事务；公共层提供明确 begin/end 生命周期，业务层负责事务开闭。
4. 首次进入编辑焦点全选；再次点击已编辑文本框时正常定位光标。
5. 数值步进按类型执行：整数不出现小数步进；浮点保留配置精度；超出约束时按调用方明确策略处理。
6. 单位只负责显示与语义，不改变底层数值类型；无单位字段不显示单位。
7. 无效输入不得静默写入模型；错误提示、恢复和焦点策略由调用方明确配置。
8. 键盘操作必须可用；鼠标拖动不能成为唯一数值编辑方式。
9. 不改变已有撤销、重做、自动保存、实时预览、模型校验及业务回调时机。

## 6. F04 施工顺序

- F04-02：扩展现有公共基础样式，先解决 28 DIP 合同冲突与状态令牌。
- F04-03：统一 TextInput 与校验/错误反馈。
- F04-04：统一数值输入和手势机制；修复 I-019、I-020、I-022；保留业务事务语义。
- F04-05：统一 ComboBox、CheckBox、RadioButton、ToggleSwitch、多选和分段选择。
- F04-06：统一 Slider / Range Slider。
- F04-07：按索引命中项逐批接入 XYS、XYA、XYL、XYR、XYV 及通用编辑器。
- F04-08：清理确认重复项、回写索引、Release/单测/Parser/5+100/SRP/XYT CPU/run/GUI 完整验收。

每批先查询索引，只读取命中源码；每个新发现问题即时登记。不得以全仓静态关键词命中直接认定重复，不得以源码提交替代真实验收。

## 7. 范围保护

本轮不做：

- 不重写 Avalonia 原生控件模板，除已存在 CheckBox glyph 适配的必要维护外。
- 不重做专业资产/实体/文件选择业务。
- 不修改数据协议、资产协议、专业系统模型及持久化结构。
- 不擅自改变数值步进默认值、单位、范围、精度、撤销或自动保存时机。
- 不建设 Gallery，不创建仅展示而不接入生产的演示控件。
- 不为统一外观而强制所有控件使用完全相同的高度；仅遵循已冻结 A–F 合同及本文件明确尺寸。

## 8. 验收口径

- 公共 UI 程序集无专业系统依赖。
- 现有入口兼容，所有变更均有实际生产调用。
- 数值类型、单位、范围、精度和提交语义正确。
- 拖动、Shift/Ctrl、方向键、Enter/Esc、失焦、撤销事务逐项验证。
- Text / Selection / Boolean / Range 状态与浅深主题一致。
- 目标专业系统实际界面逐批 GUI 验收。
- Release 0W0E、现有单测、Parser、5+100、SRP、XYT CPU、run 产物同步均由真实执行结果确认。
- Source Issue Index 保留历史记录并登记每批施工与验证证据。

**本文件冻结设计，不授权跳过分批实施和验收；源码施工从 F04-02 开始。**
