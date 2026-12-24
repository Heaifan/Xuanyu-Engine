# XYUI-B02-F05-04｜专业容器与业务调用点语义令牌统一

- 日期：2026-12-25
- 分支：XYUI
- 基线：518ecf7457cf34ecf62edcb267f32cb0d8ff4b2c
- 范围：专业容器、原生树节点、资产卡片与对话框公共样式调用点
- 状态：源码已提交；等待本机门禁

## 施工目标

将 F05-02 已建立、F05-03 已接入公共原生控件的圆角与边框厚度语义令牌，继续接入专业容器及业务调用点。只替换与既有令牌数值完全等价的字面值或兼容别名，不改变视觉结果。

## 本批修改

1. `EditorContainerLayout.Frame`
   - 统一面板框使用 `RadiusStandard` 与 `BorderThicknessStandard`。
   - 折叠标题使用 `RadiusFlush`。
2. `EditorNativeTreeLayout.Caption`
   - 专业目录类型标识使用 `RadiusCompact`。
3. `EditorCollectionStyles.ConfigureAssetCard`
   - 资产卡片使用 `RadiusStandard` 与 `BorderThicknessStandard`。
4. `EditorDialogChrome.Frame`
   - 工具窗口/对话框外框使用 `RadiusStandard` 与 `BorderThicknessStandard`。

## 明确保留

- `EditorNavigationLayout.DocumentTab` 的底部 2 DIP 指示线及零边框。
- `WorkspacePanelHeader`、对话框标题栏的单边 1 DIP 分隔线。
- `EditorNativeTreeLayout` 树节点左侧 2 DIP 选中指示线。
- 树行、检查器行、分页按钮、资产卡片和弹窗的既有尺寸、间距、字体、颜色、状态资源及业务行为。
- 专用布局/模板几何不因数值相近而强制套用统一厚度令牌。

上述单边边框和指示线属于方向性几何，当前公共令牌是均匀 Thickness；不以统一令牌替换后改变边缘方向或视觉厚度。

## 明确不做

- 不新增公共控件、包装器或主题体系。
- 不修改专业业务调用逻辑、布局尺寸、Padding、Margin、模板及交互。
- 不进行全仓无差别数值替换。
- 不重复已通过的 F05-03 GUI 项目。

## 验收

Windows Release `-warnaserror`、Parser（解析实际完整验收脚本）、5+100/SRP、XYT CPU 与 run 同步以本机输出为准。本批仅替换数值等价的样式引用，未引入新的 GUI 行为；不以截图或提交记录替代自动化门禁。
