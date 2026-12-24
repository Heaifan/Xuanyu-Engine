# XYUI B02-F04-03｜全局文本输入控件体系定点审查与设计冻结

- 日期：2026-12-24
- 仓库：Heaifan/Xuanyu-Engine
- 分支：XYUI
- 审查基线：6aefbca8c5baaec99dc9f8ebe0e8f995d7c2e9e9
- 继承：B02-F04-01 A+B+C+D+E 架构冻结；B02-F04-input-controls.md
- 状态：定点审查完成；本批设计冻结；开始 F04-03 源码施工

## 1. 本批目标

统一 XYUI 全局普通文本输入的基础视觉与状态表现，清理已确认的局部样式覆盖；保留各专业系统的文本语义、校验、提交时机、自动保存和编辑器特有行为。

本批范围是 TextBox，不借机重写 ComboBox、数值字段、代码编辑器或业务表单。

## 2. 源码审查结论

| 位置 | 已确认现状 | 本批处理 |
|---|---|---|
| `XuanYu.UI/Theme/Foundation/EditorControlStyles.cs` | 已存在全局 TextBox 样式，统一 MinHeight=28、Ui 字体、Body 字号、8 DIP 水平 Padding、4 DIP 圆角及 1 DIP 边框；AcceptsReturn=true 有 8×5 DIP Padding 与顶部对齐覆盖 | 扩展只读/禁用状态令牌；不新增平行 InputStyles |
| `XuanYu.Editor/EditorApp.cs` | Initialize() 已调用 EditorControlStyles.Install(this) | 保持现有安装入口，不改启动顺序 |
| `XysPanel.Inspector.cs` | JSON 属性 TextBox 局部设置 FontSize=12，覆盖公共 Body 字号 | 移除局部字号覆盖，回归公共字号 |
| `LogPanel.cs` | 搜索 TextBox 局部设置 Caption 字号，低于标准输入正文 | 搜索框回归公共 Body 字号；保留宽度与实时过滤 |
| `LeftProjectPanel.Recent.cs` | 普通名称输入继承全局样式；描述框使用 AcceptsReturn=true、Wrap、MinHeight=68；只读路径/GUID 使用 IsReadOnly | 保留多行高度及只读语义，验证统一状态表现 |
| `ProjectWorkspaceCenter.Browse.cs` | 搜索框未覆盖公共字体/高度，TextChanged 驱动过滤 | 不改业务行为 |
| `EditorJsonSourceView.cs`、`XyvPanel.Source.cs`、`ProjectWorkspaceCenter.TextPreview.cs` | 代码/JSON 编辑器有独立字体、透明背景、只读和滚动配置 | 明确作为代码编辑器特例，不强制改成普通文本输入外观 |
| `LeftTreeRow.Rename.cs` | 树行内联重命名使用 23 DIP 特定高度、无边框输入和动态宽度 | 保留紧凑内联编辑合同，不套用普通表单高度 |
| `RightNumberField.*` | 数值字段具有独立精度、拖动、键盘步进和编辑生命周期 | 排除本批，禁止覆盖 |

## 3. 冻结视觉合同

### 普通单行文本输入
- 最小高度：28 DIP。
- 字体：EditorFontStyles.Ui。
- 字号：EditorControlStyles.FontSize（公共 Body）。
- 水平 Padding：8 DIP。
- 圆角：4 DIP。
- 边框：1 DIP。
- 背景、前景、边框、焦点色继续引用 EditorTheme。

### 多行文本输入
- AcceptsReturn=true 时保留 8 DIP 水平、5 DIP 垂直 Padding。
- VerticalContentAlignment=Top。
- 业务指定的 MinHeight/Height、TextWrapping、滚动行为保持不变。
- Enter 默认换行，不由公共样式绑定提交动作。

### 只读与禁用
- 只读仍允许文本选择与复制；视觉上与可编辑输入区分。
- 禁用状态使用主题 Disabled 令牌，不改变 IsEnabled 业务状态。
- 不把只读误设为禁用；不改变焦点/键盘可达性。

### 错误状态
- 本批不创建第二套业务校验机制。
- 错误状态继续由调用方控制；公共视觉扩展仅在有真实调用点和验证方式时接入。
- 不以文本颜色作为唯一错误提示。

### 明确特例
- JSON/代码编辑器：保留 Code 字体、透明背景、行号/光标位置、实时草稿及专属滚动。
- 树行内联重命名：保留紧凑尺寸与动态宽度。
- 数值输入：遵循 F04-02 已验收实现。
- 搜索输入：视觉继承普通单行输入，过滤逻辑、清空行为和防抖由业务层决定。

## 4. 架构与范围保护

1. 继续使用 `EditorControlStyles.Install(Application)`，不新增包装器或平行主题类。
2. XuanYu.UI 只负责 Avalonia 控件样式与主题状态，不依赖专业业务程序集。
3. 专业调用方保留文本格式、校验、提交/取消、自动保存、实时预览及撤销语义。
4. 仅清理经定点审查确认与公共合同冲突的局部视觉覆盖。
5. 不批量删除所有 TextBox 的本地属性；代码编辑器、内联重命名、多行编辑等有意特例必须保留。
6. 不建设 Gallery，不新增无生产调用的演示控件。

## 5. 本批实施顺序

- F04-03-A：扩展公共 TextBox 只读/禁用主题状态。
- F04-03-B：修复已确认的局部字号覆盖（XYS 属性输入、日志搜索输入）。
- F04-03-C：按索引命中项复核其余普通输入；特例只登记，不强行统一。
- F04-03-D：更新 Source Issue Index，完成 Release、Parser、5+100、SRP、XYT CPU、run 同步及 GUI 验收。

## 6. 验收清单

- 普通单行输入 28 DIP、公共 Body 字号、8 DIP 水平 Padding、4 DIP 圆角。
- 多行输入 Enter 换行、顶部对齐、原高度和滚动不变。
- 只读路径/GUID 可选中复制，但不可编辑。
- 禁用输入的背景/前景/边框可辨识，浅色/深色主题一致。
- XYS 属性输入和日志搜索输入不再局部覆盖公共 Body 字号。
- 搜索实时过滤、Enter 提交、自动保存、JSON 草稿、代码编辑器行为均保持原样。
- Release 0W0E；Parser、5+100、SRP、XYT CPU、run 同步及 GUI 结果以实际执行记录为准。

**本文件为 F04-03 本批设计冻结与施工边界；未通过实际 GUI 验收前不得标记整批完成。**
