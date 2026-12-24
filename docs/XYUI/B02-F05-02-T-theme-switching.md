# XYUI-B02-F05-02-T｜全局主题切换与持久化管理

- 日期：2026-12-25
- 分支：XYUI
- 基线：cbe587983243ce0d5da27e8d13060d699b56675b
- 状态：源码已提交，等待本机构建与 GUI 验收

## 目标

为 F05 深色主题验收提供正式、可发现、可持久化的主题入口。用户可在「视图 → 外观主题」选择浅色主题、深色主题或跟随系统。

## 实现合同

- 主题模式：System / Light / Dark。
- 主题入口位于顶部「视图 → 外观主题」，使用原生 Radio MenuItem，当前模式有明确勾选状态。
- System 使用 Avalonia 的 ThemeVariant.Default，继承操作系统当前主题；Light / Dark 分别固定为 ThemeVariant.Light / Dark。
- 自定义 EditorTheme Brush 配色根据 Application.ActualThemeVariant 同步更新，不另建一套颜色系统。
- 监听 Application.ActualThemeVariantChanged，按实际生效主题原位更新 EditorTheme 现有 Brush。不得订阅 Avalonia 12.1.x 的 IPlatformSettings.ColorValuesChanged 直接刷新全局视觉资源，避免其在弹窗/下拉弹出时产生非系统主题变更通知。
- 用户设置保存在 LocalApplicationData/XuanYuEngine/Editor/theme.json，不写入仓库或项目目录。
- 兼容旧环境变量 XYE_UI_THEME=Dark/Light：只有尚无有效持久化设置时作为初始回退值。
- 主题切换不重建主窗口、不重建控件、不改变布局与交互；原 Brush 实例原位更新。

## 修改文件

- 新增 src/XYUI/XuanYu.Editor.UI/Theme/Foundation/EditorThemeManager.cs。
- 修改 src/XuanYu.Editor/EditorApp.cs：启动时初始化主题管理器。
- 修改 src/XYUI/XuanYu.Editor.UI/Top/Navigation/TopMenuBar.cs：视图菜单新增外观主题单选子菜单。
- 更新 docs/XYUI/audit/source-issue-index.md。

## 验收

1. 首次启动默认跟随系统；可选择浅色或深色。
2. 选择后主窗口现有界面即时切换，菜单勾选状态正确。
3. 退出并重新启动后恢复上次选择。
4. System 模式下修改操作系统主题，编辑器自动切换。
5. 浅色/深色下按钮、输入、选择器、面板、属性检查器、日志、菜单和弹窗均保持可读。
6. EditorTheme.Border 与 EditorButtonPalette.Border 仍引用同一 Brush 实例。
7. 不改变 F04 输入行为、工作台布局、资源浏览器、时间轴及业务逻辑。

## 当前证据状态

源码提交和 GitHub 回读后，仍需本机 Windows Release、Parser、5+100、SRP、XYT CPU、run 同步及 GUI 实测。XYT 若返回 NO_ENGINE_TESTS，应如实记录为没有可执行引擎测试任务，不宣称引擎测试通过。
