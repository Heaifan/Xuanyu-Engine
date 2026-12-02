# XYE / XYUI G–I 使用规范

设计：GHI V01；H02 修正为真实几何连接线。实装以人工验收为准。
前置规范：`standards.md`（A–F）。不得修改既有已验收交互。

## G 菜单

| ID | 设计合同 / 复用 |
| --- | --- |
| G01 | Menu，28 DIP；原生顶栏 |
| G02 | 原生下拉菜单，统一表面、边框、圆角 4、内边距 |
| G03 | ContextMenu，复用 G02 资源 |
| G04 | 原生子菜单及细线 Chevron，保留键盘导航 |
| G05 | MenuItem，最小行高 28 DIP、13 DIP 正文、16 DIP 图标，快捷键右对齐 |
| G06 | MenuItemToggleType.CheckBox，原生勾选状态，不用字符模拟 |

统一入口 `EditorMenuStyles.Install`；已有 `LeftMenuStyle` 仅提供菜单和图标构造。保留真实可用命令与快捷键，不为设计稿补造业务命令。危险操作使用 Error 语义色。

## H 列表与树

| ID | 设计合同 / 复用 |
| --- | --- |
| H01/H03 | ListBox / ListBoxItem，普通单行最小 24 DIP，允许复合内容增高 |
| H02/H04 | 复用 F06、LeftTreeGuide、EditorNativeTreeLayout；24 DIP 行高、5 DIP 缩进、1 DIP 真实连接线 |
| H05/H06 | WrapPanel 自适应换行；已有资产缩略图，4 DIP 圆角，1 DIP 边框；选中 Accent 边框及 AccentSoft 背景 |
| H07/H08/H09 | 数据表格合同：24 DIP 数据行、28 DIP 列标题、真实排序状态；尚未接入的 DataGrid 不提前安装依赖 |

H02 连接线使用 DrawingContext 或真实矢量几何；不得以 `├`、`└`、`│` 等字符模拟。末端只画到最后子节点中心；叶节点不显示展开箭头。场景、组织、图层、资产目录树复用既有布局，不重新建立树数据模型。

## I 弹窗与反馈

| ID | 设计合同 / 复用 |
| --- | --- |
| I01–I04 | 原生 Window + EditorDialogChrome；自定义 30 DIP 标题栏、仅关闭按钮、1 DIP 边框及 4 DIP 内容外框圆角；所属窗口居中，内容留白 12 DIP；取消在左、Accent 确认在右，消息类仅确定；保留 ShowDialog、Esc、焦点及原始业务回调 |
| I05 | 原生 ToolTip：11 DIP、4 DIP 圆角，随主题 |
| I06 | 现有 Popup / Flyout，靠近触发器，复用 E07；不改变定位逻辑 |
| I07 | Toast 设计合同；现有状态反馈保留，未接入通知宿主不宣称实装 |
| I08 | `EditorFeedbackStyles.ErrorClass`，主题 Error 色，11 DIP，允许换行 |
| I09 | `EditorFeedbackStyles.EmptyClass`，主题辅助文本色，12 DIP 留白 |
| I10 | 原生 Window + EditorDialogChrome；30 DIP 自定义标题栏，BorderOnly 保留原生缩放边框与工具窗口生命周期 |

不新增 UI 框架，不新增业务功能，不改 J。未验证或尚无现有运行入口的类型不视为已完成。Release 0W0E、既有测试及人工 GUI 验收后才更新验收状态。

GHI-R02：已提供弹窗外壳及现有主要操作入口的修正代码，等待 Windows 真机验收；未确认的其他局部弹窗不标记通过。平台窗口阴影及边缘裁切以原生窗口管理器能力为准；不增加透明窗口或平台专用阴影代码。文件选择器继续使用系统 StorageProvider。I07 未实装，不在本轮新增。