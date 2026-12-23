using Avalonia.Input;

namespace XuanYu.Editor.UI.Top.Shortcuts;

internal readonly record struct ShortcutStroke(Key Key, KeyModifiers Modifiers)
{
    public bool Matches(KeyEventArgs e) => e.Key == Key && e.KeyModifiers == Modifiers;
    public override string ToString() => string.Join("+", Parts());
    private IEnumerable<string> Parts()
    {
        if (Modifiers.HasFlag(KeyModifiers.Control)) yield return "Ctrl";
        if (Modifiers.HasFlag(KeyModifiers.Alt)) yield return "Alt";
        if (Modifiers.HasFlag(KeyModifiers.Shift)) yield return "Shift";
        yield return Key switch
        {
            Key.D0 => "0", Key.D1 => "1", Key.D2 => "2", Key.D3 => "3", Key.D4 => "4",
            Key.D5 => "5", Key.D6 => "6", Key.D7 => "7", Key.D8 => "8", Key.D9 => "9",
            _ => Key.ToString()
        };
    }
}

internal sealed record ShortcutCommand(string Id, string Label, ShortcutStroke Default, string Scope);

internal static class ShortcutCatalog
{
    internal static readonly ShortcutCommand[] Commands =
    [
        new("workspace.project", "项目工作域", new(Key.D1, KeyModifiers.Alt), "导航"),
        new("workspace.world", "世界工作域", new(Key.D2, KeyModifiers.Alt), "导航"),
        new("workspace.terrain", "地形工作域", new(Key.D3, KeyModifiers.Alt), "导航"),
        new("workspace.simulation", "模拟工作域", new(Key.D4, KeyModifiers.Alt), "导航"),
        new("workspace.tools", "工具工作域", new(Key.D5, KeyModifiers.Alt), "导航"),
        new("simulation.start", "开始 / 继续", new(Key.F6, KeyModifiers.None), "模拟"),
        new("simulation.pause", "暂停", new(Key.F7, KeyModifiers.None), "模拟"),
        new("simulation.stop", "停止", new(Key.F6, KeyModifiers.Shift), "模拟"),
        new("simulation.step", "单步", new(Key.F8, KeyModifiers.None), "模拟"),
        new("asset.saveCurrent", "保存当前资产", new(Key.S, KeyModifiers.Control), "全局"),
        new("asset.saveAll", "保存全部资产", new(Key.S, KeyModifiers.Control | KeyModifiers.Shift), "全局"),
        new("edit.undo", "撤销", new(Key.Z, KeyModifiers.Control), "编辑"),
        new("edit.redo", "重做", new(Key.Y, KeyModifiers.Control), "编辑"),
        new("project.new", "新建项目", new(Key.N, KeyModifiers.Control | KeyModifiers.Shift), "全局"),
        new("project.open", "打开项目", new(Key.O, KeyModifiers.Control), "全局"),
        new("project.close", "关闭项目", new(Key.W, KeyModifiers.Control | KeyModifiers.Shift), "全局"),
        new("resource.refresh", "刷新资源 / 最近项目", new(Key.F5, KeyModifiers.None), "资源"),
        new("edit.copy", "复制（当前焦点）", new(Key.C, KeyModifiers.Control), "编辑"),
        new("edit.cut", "剪切（当前焦点）", new(Key.X, KeyModifiers.Control), "编辑"),
        new("edit.paste", "粘贴（当前焦点）", new(Key.V, KeyModifiers.Control), "编辑"),
        new("edit.rename", "重命名（当前焦点）", new(Key.F2, KeyModifiers.None), "编辑"),
        new("edit.delete", "删除（当前焦点）", new(Key.Delete, KeyModifiers.None), "编辑"),
        new("edit.selectAll", "全选（当前焦点）", new(Key.A, KeyModifiers.Control), "编辑"),
        new("edit.duplicate", "复制副本（当前焦点）", new(Key.D, KeyModifiers.Shift), "编辑"),
        new("edit.search", "搜索（当前焦点）", new(Key.F, KeyModifiers.Control), "编辑"),
        new("view.select", "世界 · 选择工具", new(Key.Q, KeyModifiers.None), "视口"),
        new("view.move", "世界 · 平移工具", new(Key.W, KeyModifiers.None), "视口"),
        new("view.rotate", "世界 · 旋转工具", new(Key.E, KeyModifiers.None), "视口"),
        new("view.scale", "世界 · 缩放工具", new(Key.R, KeyModifiers.None), "视口"),
        new("view.focus", "聚焦选择 / 动画适配", new(Key.F, KeyModifiers.None), "视口"),
        new("view.fit", "还原 / 适配画布", new(Key.Home, KeyModifiers.None), "视口"),
        new("layout.bottom", "折叠 / 展开底部面板", new(Key.J, KeyModifiers.Control), "布局"),
        new("layout.left", "折叠 / 展开左侧面板", new(Key.B, KeyModifiers.Control), "布局"),
        new("layout.right", "折叠 / 展开右侧面板", new(Key.B, KeyModifiers.Control | KeyModifiers.Alt), "布局"),
        new("layout.maximize", "最大化 / 恢复工作区", new(Key.Space, KeyModifiers.Control), "布局"),
        new("workspace.closeDocument", "关闭当前专业页签", new(Key.W, KeyModifiers.Control), "专业工作台"),
        new("xyr.breakpoint", "切换断点", new(Key.F9, KeyModifiers.None), "XYR"),
        new("xyv.insertKey", "插入关键帧", new(Key.I, KeyModifiers.None), "XYV"),
        new("xyv.play", "播放 / 暂停动画", new(Key.Space, KeyModifiers.None), "XYV"),
        new("xyv.solo", "独显图层 / 通道", new(Key.Divide, KeyModifiers.None), "XYV"),
        new("xyv.hideChannel", "隐藏所选通道", new(Key.H, KeyModifiers.None), "XYV"),
        new("xyv.showChannels", "恢复全部通道", new(Key.H, KeyModifiers.Alt), "XYV"),
        new("xyv.resetZoom", "重置画布缩放", new(Key.D0, KeyModifiers.Control), "XYV"),
        new("workspace.hub", "专业工作台选择器", new(Key.Tab, KeyModifiers.None), "导航")
    ];

    private static readonly ShortcutStroke[] Reserved =
    [
        new(Key.C, KeyModifiers.None), new(Key.Insert, KeyModifiers.None),
        new(Key.W, KeyModifiers.None), new(Key.E, KeyModifiers.None), new(Key.R, KeyModifiers.None), new(Key.F, KeyModifiers.None),
        new(Key.Z, KeyModifiers.Control | KeyModifiers.Shift), new(Key.F4, KeyModifiers.Alt),
        new(Key.Enter, KeyModifiers.Control), new(Key.A, KeyModifiers.Shift),
        new(Key.R, KeyModifiers.Shift), new(Key.G, KeyModifiers.None), new(Key.S, KeyModifiers.None), new(Key.B, KeyModifiers.None),
        new(Key.A, KeyModifiers.None), new(Key.D, KeyModifiers.None), new(Key.F, KeyModifiers.Shift),
        new(Key.F, KeyModifiers.Alt), new(Key.F, KeyModifiers.Shift | KeyModifiers.Alt),
        new(Key.Up, KeyModifiers.None), new(Key.Down, KeyModifiers.None),
        new(Key.Left, KeyModifiers.None), new(Key.Right, KeyModifiers.None),
        new(Key.Left, KeyModifiers.Shift), new(Key.Right, KeyModifiers.Shift),
        new(Key.Add, KeyModifiers.None), new(Key.Subtract, KeyModifiers.None),
        new(Key.OemPlus, KeyModifiers.None), new(Key.OemMinus, KeyModifiers.None),
        new(Key.Add, KeyModifiers.Shift), new(Key.Subtract, KeyModifiers.Shift),
        new(Key.OemPlus, KeyModifiers.Shift), new(Key.OemMinus, KeyModifiers.Shift)
    ];

    internal static bool IsReserved(ShortcutStroke stroke) => Reserved.Contains(stroke) ||
        (stroke.Modifiers & ~(KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Shift)) != KeyModifiers.None ||
        stroke.Key is Key.Escape or Key.Enter or Key.Back or Key.LeftCtrl or Key.RightCtrl or
            Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.None ||
        (stroke.Modifiers == KeyModifiers.None && (int)stroke.Key >= (int)Key.D0 && (int)stroke.Key <= (int)Key.D9);
}