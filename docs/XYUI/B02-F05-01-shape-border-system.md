# XYUI-B02-F05-01｜全局圆角与边框体系统一设计冻结

- 日期：2026-12-25
- 仓库：Heaifan/Xuanyu-Engine
- 分支：XYUI
- 审查基线：28dd04849946327c6b27acc11eca1ba4b30ce70d
- 继承：XYUI A–F 使用规范；B02-F04 全局输入控件体系
- 状态：设计冻结；仅本文件与 SVG 参考图入库，未修改运行时源码

## 1. 本批目标

为 XYUI 建立统一、可解释、可复用的圆角与边框语义，消除同一视觉职责由多个位置各自维护的情况。

本批只冻结视觉基础，不调整控件布局、尺寸、间距、输入交互、专业业务或工作台结构。

本轮不以“所有控件外观必须相同”为目标，而是明确哪些场景使用标准圆角、紧凑圆角、无圆角及轨道圆角；哪些场景使用标准边框、强调边线或无边框。

## 2. 审计基线与事实

已核对：
- 仓库 Heaifan/Xuanyu-Engine，分支 XYUI，HEAD 为 28dd04849946327c6b27acc11eca1ba4b30ce70d。
- 仓库写权限可用；本批未修改任何运行时源码。
- docs/XYUI/standards.md 已冻结普通按钮/单行输入圆角 4 DIP、边框 1 DIP；面板/分组标题圆角 4 DIP、边框 1 DIP；树行圆角 3 DIP；ToggleSwitch 轨道圆角 8 DIP；选中线 2 DIP。
- EditorControlStyles 已有 Radius = 4；EditorContainerLayout.Frame、EditorDialogChrome.Frame、EditorNumericInput.CreateFrame 等已使用公共或等价基础值。
- 树行、步进按钮、页签、折叠标题存在明确的紧凑或拼接场景，不应机械改成标准圆角。
- EditorTheme.Border 与 EditorButtonPalette.Border 当前分别创建、分别配置 Brush；颜色值虽保持一致，仍存在重复维护入口。

审计范围：公共 UI Theme 目录全部 19 个 C# 文件、Editor.UI Theme 中与容器/弹窗/资源浏览器/数值输入/树节点/时间轴相关的定点文件，以及 Source Issue Index 和 A–F 规范。该结果是有明确路径的定点审计，不宣称已对 769 个 XYUI 文件逐一人工审计。

## 3. 冻结：圆角语义令牌

以 DIP 为单位，定义四档：

| 语义 | 数值 | 使用场景 | 约束 |
|---|---:|---|---|
| Flush | 0 | 面板边缘拼接、扁平页签、无圆角标题行 | 仅用于相邻区域需要严密贴合的边缘 |
| Compact | 3 | 树行、紧凑步进按钮、小型状态/选择表面 | 不用于普通输入框和标准面板外框 |
| Standard | 4 | 普通按钮、TextBox、ComboBox、数值输入 Frame、卡片、面板、弹窗 | 全局默认圆角 |
| Track | 8 | ToggleSwitch 轨道及具有同等细长轨道几何的专用部件 | 不得推广到普通控件或大型容器 |

### 兼容要求

- 现有 EditorControlStyles.Radius 保留，语义为 Standard（4 DIP），不得删除或改名。
- 新增语义令牌应扩展现有 EditorControlStyles，不另建平行 ShapeTheme/RadiusTheme。
- 原生控件模板已有独立几何的部件（例如 ToggleSwitch 轨道）继续由对应公共样式负责，基础控件圆角令牌不覆盖模板内部形状。
- 圆角统一只改变视觉参数，不改变控件命中区域、布局尺寸、裁剪、焦点、模板结构或交互。

## 4. 冻结：边框语义令牌

| 语义 | 数值 | 使用场景 | 约束 |
|---|---:|---|---|
| None | 0 DIP | 内嵌文本、无边框工具按钮、无边框行内编辑 | 仅限有意嵌入父级表面的内容 |
| Standard | 1 DIP | 普通输入、选择器、卡片、面板、弹窗、分组容器 | 默认边框 |
| Emphasis | 2 DIP | 选中页签底线、树行选中侧边指示等局部强调线 | 仅用于强调指示，不得把完整控件外框加粗至 2 DIP |

### 颜色来源

- EditorTheme.Border 冻结为全局普通边框颜色的唯一主题来源。
- EditorButtonPalette.Border 保留现有公开调用兼容，但实现层应复用 EditorTheme.Border 的同一 Brush 实例，不再创建第二份相同语义的颜色状态。
- 深浅主题切换只更新共享 Brush 的颜色；不得通过局部重新创建 Brush 使已构建控件失去主题联动。
- Hover、Pressed、Focused、Selected、Disabled 等状态色继续使用现有 EditorTheme / EditorButtonPalette 对应状态令牌；本批不重新设计状态色。
- 强调边线使用现有 Accent，不创建第三套强调色。

## 5. 组件使用矩阵

| 组件/区域 | 圆角 | 边框 | 处理原则 |
|---|---:|---:|---|
| 普通 Button | 4 | 1 | 继承 A 类规范 |
| TextBox / ComboBox | 4 | 1 | 继承 B/C 类规范 |
| 普通数值输入 Frame | 4 | 1 | 保留 F04 一体式外框 |
| 普通卡片 / 面板 / 分组容器 | 4 | 1 | 统一公共容器入口 |
| 对话框外框 | 4 | 1 | 保留原生窗口行为 |
| 树节点行 | 3 | 左侧选中指示 2；其余 0 | 保留整行选中表现，不增加完整边框 |
| 步进按钮 | 3 | 依现有公共按钮样式 1 | 不扩大按钮尺寸或改变内部槽位 |
| ToggleSwitch 轨道 | 8 | 模板定义 | 保留 32×16 轨道、16×16 滑块 |
| 选中页签 | 0 | 底部强调线 2 | 保留扁平页签结构 |
| 折叠标题 | 0 | 底部分隔线 1 | 保留面板边缘拼接 |
| 资源浏览器顶部标题 | 依父容器 | 底部分隔线 1 | 不额外套嵌套圆角卡片 |
| 时间轴工具栏 | 0 | 依父容器分隔线 | 不改变时间轴原有分区结构 |
| 代码/JSON 编辑区 | 专用 | 依现有编辑器样式 | 不套用普通输入框外框 |

说明：矩阵是视觉合同，不代表所有条目都在本批修改。原有专用模板、无边框嵌入场景和已验收专业布局必须保留。

## 6. 公共实现边界

### 公共层：XuanYu.UI

- 扩展 EditorControlStyles 的现有 Radius 入口，提供语义化 CornerRadius 令牌与边框 Thickness 令牌。
- 保留 EditorControlStyles.Radius 兼容别名。
- 统一 EditorTheme.Border 与 EditorButtonPalette.Border 的底层 Brush 身份。
- 继续由 EditorSelectionStyles、CompactCheckBoxTheme、EditorToggleSwitchStyles 等现有公共入口维护原生控件模板及状态。
- 不新增独立 ShapeTheme、BorderTheme 或全新包装控件。

### 专业组合层：XuanYu.Editor.UI

- EditorContainerLayout.Frame、EditorDialogChrome.Frame、EditorNumericInput.CreateFrame、EditorContainerStyles.ApplyTreeRow 等组合入口只引用公共令牌。
- 专业组件可以选择令牌，但不得重新定义同一语义的数值。
- 专用布局（XYZ 变换字段、树行内联编辑、代码编辑器、时间轴、资源浏览器拼接区域）保留其专属结构和例外。

## 7. 保护清单

本轮及后续接入不得改变：

1. A–F 已冻结的高度、宽度、Padding、Spacing、字体与字号。
2. F04 数值输入的拖动、Shift/Ctrl 倍率、方向键、Enter/Esc、提交和撤销事务。
3. ComboBox、CheckBox、RadioButton、ToggleSwitch 原生模板、键盘、焦点与可访问性语义。
4. F04 已确认的 XYL 检查器边框、XYZ 专用字段布局及轴色条。
5. 树节点整行选中、拖放、右键、展开折叠与连接线。
6. 时间轴、资源浏览器、专业工作台的分区、滚动与命中区域。
7. 深浅主题的运行时切换和已创建控件的主题联动。

不得为了“统一圆角”给所有 Border 增加 CornerRadius；不得为了“统一边框”给内嵌内容增加重复边框；不得把强调线解释为完整控件的 2 DIP 外框。

## 8. 后续施工拆分

- F05-02：公共令牌实现。仅扩展现有 EditorControlStyles；建立 Border Brush 单一来源；保留旧 API。
- F05-03：公共容器及原生控件接入。按真实调用点接入 Button、TextBox、ComboBox、ToggleSwitch、CheckBox、RadioButton。
- F05-04：专业容器定点接入。核对面板、弹窗、树行、资源浏览器与时间轴的例外，清理已确认的重复字面值。
- F05-05：全局回归与索引更新。核对浅/深主题、边框/圆角状态、F04 保护项及真实生产调用点。

每批必须先核对最新 HEAD 和 Source Issue Index；按命中路径定点读取；只改确认属于同一语义的重复实现。发现不确定的局部尺寸或专用布局时登记，不擅自扩大施工。

## 9. 验收口径

### 源码与架构
- 所有语义令牌只有一个公共定义入口。
- EditorControlStyles.Radius 等既有公共 API 保持兼容。
- EditorTheme.Border 与 EditorButtonPalette.Border 引用同一 Brush 实例。
- 公共层不引用 Editor.Core、World 或专业系统程序集。
- 无新增平行主题类，无不必要包装控件。
- 所有修改均有真实生产调用点或公共入口调用证据。

### 视觉与交互
- 4 DIP 标准圆角、3 DIP 紧凑圆角、0 DIP 拼接、8 DIP ToggleSwitch 轨道正确。
- 1 DIP 普通边框、2 DIP 局部强调线、0 DIP 无边框场景正确。
- 深浅主题切换后所有已创建控件同步更新边框颜色。
- 不出现双层边框、边缘缝隙、裁剪异常或圆角造成的内容截断。
- F04 输入、选择、数值、XYZ、树节点、时间轴和资源浏览器行为无回归。

### 工程门禁
- Windows Release 0W0E。
- Parser 解析实际提供的完整验收脚本文本，错误 0。
- 5+100、SRP、XYT CPU 以本机真实输出为准。
- run 产物同步 PASS 后才进行 GUI 验收。
- GUI 按真实生产调用点检查浅色/深色主题。
- Source Issue Index 更新源码路径、调用入口、接入状态及源码/Release/GUI 证据。

**本文件冻结 F05-01 设计，不授权跳过 F05-02～F05-05 分批实施和验收。**
