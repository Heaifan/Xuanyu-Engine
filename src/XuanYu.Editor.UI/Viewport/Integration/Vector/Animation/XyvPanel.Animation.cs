using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private static Control BuildRig()
    {
        var body = new StackPanel { Spacing = 6 };
        body.Children.Add(Hint("骨骼树 · 尚未绑定"));
        body.Children.Add(Hint("插槽 · 待施工"));
        body.Children.Add(Hint("动画片段 · 待施工"));
        return Section("骨骼与图层", body);
    }

    private static Control BuildRigInspector() => Section("骨骼属性检查器",
        Hint("XYV-02 将实现骨骼变换、绑定、插值与关键帧。当前仅预览同一矢量文档。"));

    private static Control BuildTimeline()
    {
        var body = new Grid { RowDefinitions = new("30,*"), ColumnDefinitions = new("180,*") };
        var controls = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (string label in new[] { "|◀", "◀", "▶", "▶|", "循环", "关键帧", "曲线编辑" })
        {
            var button = new Button { Content = label, IsEnabled = false }; StyleButton(button);
            controls.Children.Add(button);
        }
        Grid.SetColumnSpan(controls, 2); Place(body, controls, 0);
        Place(body, Hint("动画轨道 · 暂无骨骼"), 1);
        var lanes = new Grid { Background = EditorTheme.ViewportBg, ClipToBounds = true };
        lanes.Children.Add(new XyvGrid());
        lanes.Children.Add(Hint("XYV-02 · 时间轴预留区（不可编辑）"));
        Place(body, lanes, 1, 1);
        return Section("动画时间轴", body);
    }
}