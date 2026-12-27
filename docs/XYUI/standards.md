# XYE / XYUI A–F 使用规范

适用：玄域引擎所有工作区及 XYV、XYA、XYS、后续 XYLab。AB/CD 已人工验收；EF 设计已确认，EF-R01 人工验收 17/17；R02 用户确认验收通过；R03 实装以实际验收为准。

## 共享入口

- EditorTheme：主题颜色。浅色、深色共用结构，不因主题切换改变内容颜色。
- EditorControlStyles：原生 Button、TextBox 的基础样式。
- EditorSpacing：4 DIP 基础间距令牌及 Compact/Standard 属性检查器密度配置。
- EditorToolStyles.Configure / Paint：紧凑工具按钮及状态。旧 TopToolRow 调用转发至此。
- EditorSelectionStyles：原生选择控件；现位于 XuanYu.UI 公共程序集；ApplyCombo 用于清除必要的局部覆盖。
- EditorDisplayStyles：LabelClass、ValueClass、HintClass 与进度条样式。
- EditorInspectorStyles：属性检查器组合结构；RightPropertyGroup、RightObjectHeader、WorkspacePanelHeader 复用现有实现。
- EditorContainerStyles / EditorContainerLayout：容器尺寸、面板、折叠标题、分隔线和树节点样式。
- EditorNavigationLayout：文档页签与分页；EditorNativeTreeLayout：原生 TreeView 标题布局；复用 LeftTreeGuide。

## A 按钮 / B 输入

普通按钮及单行输入高 28 DIP，圆角 4、边框 1、字号 13、标准图标 16、横向图文间距 6、水平内边距 8 DIP。
TOP 和紧凑绘图工具使用 36×34 DIP；图标 12×12、文字行 10、字号 8.5、图文间距 2，上下留白各 5 DIP。TOP 第二行 40 DIP。
工具按钮调用 EditorToolStyles.Configure(button, 完整名称, 图标路径, 短名称)，切换状态使用 Paint。不得自行复制图文布局。普通操作按钮和仅图标操作不强制改成紧凑图文按钮。
数值使用现有数值编辑机制；首次进入编辑焦点全选，再次点击正常定位光标；拖动调节支持 Shift 精调、Ctrl 快调，一次连续拖动一次撤销。复合输入复用基础输入。属性检查器内可编辑单行 TextBox 必须保留公共背景、1 DIP 边框、圆角、字体族与字号；只有表格行内联编辑等明确无边框场景才允许局部透明化。数值型字段按真实数据类型接入 EditorNumericInput，布尔/枚举/字符串不得套用数值步进。

## C 选择

| ID | 规范 | 复用方向 |
| --- | --- | --- |
| C01 | 复选框 13×13 | CheckBox |
| C02 | 单选框 13×13 | RadioButton |
| C03 | 开关 32×16；行高 24；标签与开关间距 4 DIP | ToggleSwitch |
| C04 | 下拉 28 高；候选行最小 24 | ComboBox |
| C05 | 多选 | Popup + CheckBox |
| C06 | 分段选择 | 原生按钮组合 |
| C07 | 滑块轨道 4 DIP、手柄 12 DIP；最小行高 24 DIP；公共字体字号；保留原生步进、拖动、键盘及 ValueChanged 语义 | Avalonia Slider |
| C08 | 双手柄共享轨道；两个值始终满足 Minimum ≤ LowerValue ≤ UpperValue ≤ Maximum；默认允许两手柄重合，不允许交叉；拖动手柄到另一手柄位置时停在边界；步进、键盘、禁用及值变更语义由组件统一提供 | 当前无公共 RangeSlider，暂不新建包装器；待真实生产调用点确认后实现 |
| C09 | 颜色选择 | 复用已有颜色面板 |
| C10 | 渐变选择 | 色标 + 颜色选择 |
| C11 | 资产选择 | XYA |
| C12 | 实体选择 | 现有实体数据及组织树 |
| C13 | 文件选择 | StorageProvider + 路径输入 |
| C14 | 目录选择 | StorageProvider + 路径输入 |

CheckBox、RadioButton、ToggleSwitch 与 ComboBox 共用 EditorFontStyles.Ui 和 Body 字号；CheckBox/RadioButton glyph 为 13×13 DIP，ToggleSwitch 为 32×16 DIP。 C03 使用 Avalonia 原生 ToggleSwitch；开关轨道 32×16 DIP、圆角 8 DIP、滑块 16×16 DIP，最小行高 24 DIP，字体族与字号引用公共令牌；保留原生 IsChecked、命令、键盘及可访问性语义。当前不扩大点击命中区域，整行点击需由实际业务布局明确提供。多选按 Popup + CheckBox 组合，分段选择按原生互斥 Button 组合；必须由真实业务调用点驱动，不为凑齐控件目录创建闲置包装器。 C05 多选项切换后保持 Popup 打开，选择集合由调用方持有；搜索/筛选只影响可见项，不清除未显示项的已选状态；Escape 或失焦关闭弹层。C06 各按钮属于同一互斥组，任一时刻至多一个选中项；点击已选项不清空选择，键盘焦点与禁用状态遵循原生按钮语义。当前未冻结额外尺寸，不为两类组合强制创建独立控件包装器。

RadioButton（C02）采用 Avalonia 原生控件；圆环 13×13 DIP、内部圆点 5×5 DIP、最小行高 24 DIP、文字间距 6 DIP、字号 12 DIP。控件水平 Stretch，内容左对齐，整行（圆环、文字及同行空白）均为点击与悬停命中区域；同组互斥，已选项再次点击不清空。方向键切换组内选项，Space 选择焦点项，Tab 进入/离开单选组。禁用状态整行不可操作。

下拉与折叠使用细线 Chevron，实际展开朝下，折叠朝右。不可展开的对象行不显示展开箭头。下拉宽度按内容、边距及箭头占位确定，禁止为所有下拉框写死统一宽度。工具工作区选择框 MinWidth=144 DIP，不设固定 Width。

## D 信息显示

| ID | 规范 | 复用方向 |
| --- | --- | --- |
| D01 | 标签正文 13、辅助 11 DIP | TextBlock |
| D02 | 数值右对齐 | TextBlock + 格式 |
| D03 | 标准图标 16、紧凑图标 12 | SVG / PathIcon |
| D04 | 图像 | Image |
| D05 | 缩略图 | 现有预览能力 |
| D06 | 标签高 22、圆角 3 | Border + TextBlock |
| D07 | 独立色块 28×28 | Border + Brush |
| D08 | 状态圆点 8 | 圆点 + TextBlock |
| D09 | 横向进度条最小 8 | ProgressBar |
| D10 | 加载 | 不确定进度 / 20×20 环形设计 |
| D11 | 动画显示 | XYV 动画运行时 |

上述为设计合同；尚未使用或尚未完整实现的类型不视为已有运行时能力，不为凑齐目录提前造控件。
主题颜色仅作用于界面，不修改 SVG、实体符号、渐变、地形分色及动画内容。

## E 容器 / F 导航

| ID | 规范 |
| --- | --- |
| E01/E02 | 面板/分组标题 28 DIP，圆角 4，边框 1；标题父行 Auto |
| E03 | 折叠标题 28 DIP，Chevron 和文字垂直居中，收起不保留内容高度 |
| E04 | 页签容器复用 F02 |
| E05/E11 | 分割布局复用 GridSplitter，命中宽度 6 DIP，悬停/拖动高亮 |
| E06/E12 | ScrollViewer 复用 6 DIP 滚动条，尊重已有隐藏策略 |
| E07 | 浮动容器细边框、轻阴影；已有 Popup 保留，统一视觉尚待核验 |
| E08/E10 | 工具栏复用 AB 按钮和既有图标，分隔线 1 DIP |
| E09 | 状态栏 24 DIP，辅助字号 11，文字垂直居中 |
| F01 | 五大工作区一级导航居中，复用 A 类按钮 |
| F02 | 文档/内容页签，选中线 2 DIP |
| F03 | 模式切换复用 A 类互斥按钮组，不另建样式 |
| F04 | 面包屑采用细线 Chevron |
| F05 | 分页复用 AB 28 DIP 按钮，当前页高亮，隐藏无效端点入口 |
| F06 | 24 DIP 行高；树形每级缩进 5 DIP，1 DIP Connector Lines，整行选中高亮；叶节点与同级父节点图标对齐 |

## 属性检查器

标题及折叠分组标题 28 DIP，对象头 40 DIP，图标容器 28×28 DIP，标准输入高 28 DIP。属性检查器统一使用 EditorSpacing，不允许局部散落定义行距、组距和内边距。

默认 Compact 密度：
- 属性名称列宽 64 DIP；标签与控件间距 8 DIP。
- 同组属性行间距 4 DIP；属性组间距 12 DIP。
- 检查器内容左右内边距 8 DIP。

预留 Standard 密度：名称列宽 80 DIP、标签/控件间距 8 DIP、行间距 8 DIP、组间距 16 DIP、左右内边距 12 DIP。当前不增加用户设置 UI；密度切换通过 EditorSpacing.Density 配置，新建布局读取当前 profile，已有布局需重建后刷新。

数值输入框采用一体式外框：减号、数值、单位后缀、加号均位于同一背景/边框/圆角内；单位不得悬置在输入框外。普通数值输入字段采用统一 Frame；float32/float64/整数等普通数值属性应按实际类型与步长接入，boolean、枚举和字符串使用匹配的选择/文本控件。XYZ 变换等具有轴标签、轴色条及专用紧凑交互的复合控件属于专用组件，不强制套用普通数值框的步进器与外观；其布局和交互按专用组件规范维护。专用代码/公式编辑器和树行内联重命名不套用普通数值输入视觉。

空选择统一使用已有共享样式。属性内容按业务决定，资产详情不必伪装成实体检查器。详细冻结见 [B02-F04-05 数值输入与属性检查器紧凑布局](B02-F04-05-numeric-input-inspector-layout.md)。

## 新增 UI 门禁

1. 新控件先查原生 Avalonia 及上述共享入口，不另建 XYButton 等替代类。
2. 不为普通工作区局部调整全局尺寸；有真实新需求时先评审规范再修改共享入口。
3. 保留命令、状态、数据绑定、撤销重做；禁止视觉重构夹带业务重写。
4. Release 0W0E、现有单测、git diff --check；视觉和交互由用户人工验收。
5. 设计变更先更新本规范；未验收的实现不得标记为已完成。

G–I 后续使用规范：见 [菜单、列表与树、弹窗与反馈](ghi.md)。

### C07/C08｜滑块与范围滑块冻结定义（2026-12-24）

**C07 Slider｜已批准 A**
- 源码调用点审计：`TileMonitorWindow.Controls.cs` 的逐帧历史定位属于诊断窗口；`RightPreviewInspector.Zoc.cs` 的透明度 Slider 属于暂时停用的早期 ZOC 实验功能。两者均不作为当前活跃生产工作流的 GUI 验收依据。
- 视觉：轨道厚 4 DIP、手柄直径 12 DIP、最小行高 24 DIP；字体与字号采用公共令牌。
- 行为：保留 Avalonia Slider 的 Minimum/Maximum/Value、SmallChange/LargeChange、TickFrequency、IsSnapToTickEnabled、键盘和 ValueChanged 语义。公共样式不得改写步进、取整或业务回调。
- 当前未确认有处于活跃生产工作流的 Slider 调用点；公共样式仍统一所有现存原生 Slider。出现真实生产需求后，再选择真实调用点进行 GUI 验收。

**C08 Range Slider｜已批准 A**
- 两个手柄共享一条轨道；始终满足 Minimum ≤ LowerValue ≤ UpperValue ≤ Maximum。
- 默认允许两值相等；两个手柄不可交叉，拖动至另一手柄位置时在边界停止。
- 键盘焦点落在哪个手柄，就只调整该手柄；步进、禁用、边界和值变更由范围控件统一管理。
- 最小间距默认 0；只有业务明确需要时由调用方显式设置。
- 当前未发现真实生产调用点，本轮不创建闲置 RangeSlider，也不以两个独立 Slider 拼接代替。

**施工边界**：本轮只实施 C07 原生 Slider 的公共视觉统一，不改变两个生产调用点的数值语义；C08 仅冻结行为定义，待真实调用点出现后实现。

## 全局 UI 间距体系 V1.0

全局间距语义、基础尺度、紧凑模式/舒适模式的密度映射，以及迁移与验收规则，统一见 [XYUI 全局间距体系 V1.0](spacing-system-v1.0.md)；各等级的适用场景与反例见 [XYUI 间距应用图鉴 V1.0](references/spacing-application-gallery.svg)。两者共同构成间距设计依据。当前仍处于设计基线阶段，不代表所有生产调用点已经迁移。既有组件尺寸合同继续有效；旧规范中的间距数值须在迁移批次中逐项映射到语义设计令牌，不得机械替换。
