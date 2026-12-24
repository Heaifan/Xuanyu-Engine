# XYUI-B02-F05-03｜公共原生控件语义令牌接入

- 日期：2026-12-25
- 分支：XYUI
- 基线：f853158bddd5fb63c65b6d3bf243551c2f361024
- 范围：XuanYu.UI 公共原生控件样式入口
- 状态：源码已提交；等待本机门禁与 GUI 回归

## 审计结论

公共 Button、TextBox、ComboBox、CheckBox、RadioButton、ToggleSwitch 已有真实公共样式入口；本批不重建控件、不增加包装层，也不改变原生模板和交互。F05-03 将已有圆角/边框令牌接入仍使用等价字面值的公共样式调用点。

## 本批改动

- `EditorControlStyles.ApplyButton`：使用 `RadiusStandard` 与 `BorderThicknessStandard`，保持高度、Padding、字体、对齐不变。
- `EditorSelectionStyles`：ComboBox 统一显式使用 `RadiusStandard` 与 `BorderThicknessStandard`；TreeViewItem 使用 `RadiusCompact`；选择器高度、候选项、树行行为不变。
- `EditorToggleSwitchStyles`：Fluent 轨道圆角引用 `RadiusTrack`，继续保持 32×16 DIP 轨道、16×16 DIP 滑块。
- `EditorControlStyles.Install`：TextBox Focus 边框厚度资源复用 `BorderThicknessStandard`。
- CheckBox 的 13×13 DIP glyph 和 2 DIP 专用几何圆角、RadioButton 的原生模板 glyph、Slider 的 12×12 DIP thumb 与 6 DIP 专用圆角均保持原样；这些是模板部件专属几何，不机械套用普通控件圆角令牌。

## 明确不做

- 不修改 Button/TextBox/ComboBox 的尺寸、Padding、字体和主题状态色。
- 不修改 CheckBox/RadioButton 的原生键盘、焦点、可访问性与模板。
- 不修改 Slider 的业务数值映射、拖动行为及专用 thumb 几何。
- 不修改专业容器、面板、弹窗、树节点业务调用点；这些属于 F05-04。
- 不新增闲置包装控件或演示业务调用。

## 验收

Windows Release 0W0E；Parser 解析实际完整验收脚本文本；5+100、SRP、XYT CPU 以本机输出为准；run 同步 PASS 后，检查 Button、TextBox、ComboBox、CheckBox、RadioButton、ToggleSwitch 的浅/深主题状态及 F04 交互回归。
