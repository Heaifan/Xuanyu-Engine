using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    internal static void ConfigureCompactTool(Button button, string label, string? path = null)
    {
        StyleButton(button);
        button.Classes.Add("top-command");
        button.Width = button.MinWidth = 36;
        button.Height = 34;
        button.Padding = new Thickness(0);
        var icon = new Path { Data = StreamGeometry.Parse(path ?? IconPath(label)),
            Width = 12, Height = 12, Stretch = Stretch.Uniform,
            Stroke = button.Foreground, StrokeThickness = 1, Fill = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Center, ClipToBounds = true };
        var text = new TextBlock { Text = CompactLabel(label), FontSize = 8.5,
            Height = 10, LineHeight = 10, TextAlignment = TextAlignment.Center,
            Foreground = button.Foreground, HorizontalAlignment = HorizontalAlignment.Center };
        button.Content = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2,
            Height = 24, VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center, Children = { icon, text } };
        ToolTip.SetTip(button, label);
        Avalonia.Automation.AutomationProperties.SetName(button, label);
    }

    private static string CompactLabel(string label) => label switch
    {
        "创建立方体" => "立方体", "创建单位" => "单位", "贴地移动" => "贴地",
        "打开场景" or "打开 SVG" => "打开", "保存场景" or "保存资产" => "保存",
        "矢量编辑" => "矢量", "动画编辑" => "动画", "新建组合" => "新组合",
        "导出资产 / 另存为" => "导出", "XYV 矢量与动画" => "XYV", "XYA 资产管理" => "XYA",
        "新建文件夹" => "新目录", "新建元素" => "新元素", "重命名目录" => "改名", "删除空目录" => "删目录",
        "导入 SVG" or "导入资源" => "导入", "资源管理" => "资源",
        _ => label
    };

    private static string IconPath(string label) => label switch
    {
        "新建" or "新建元素" => "M3 1H10L14 5V15H3Z M8 6V12 M5 9H11",
        "创建立方体" => "M8 1L15 5V12L8 16L1 12V5Z M1 5L8 9L15 5 M8 9V16",
        "创建单位" => "M8 2A3 3 0 1 1 8 8A3 3 0 1 1 8 2Z M3 14Q4 10 8 10Q12 10 13 14",
        "打开" or "打开场景" or "打开 SVG" => "M1 5H6L8 7H15L12 14H1Z M1 5V2H7L9 5H14",
        "保存" or "保存场景" or "保存资产" => "M2 2H12L14 4V14H2Z M5 2V6H11V2 M5 14V9H11V14",
        "导出资源" or "导出资产 / 另存为" => "M2 6V14H14V6 M8 1V11 M4 5L8 1L12 5",
        "导入资源" or "导入 SVG" => "M2 6V14H14V6 M8 11V1 M4 7L8 11L12 7",
        "选择" => "M2 1L13 9L8 10L10 15L7 16L5 11L2 14Z",
        "平移" => "M8 1V15 M1 8H15 M5 4L8 1L11 4 M5 12L8 15L11 12 M4 5L1 8L4 11 M12 5L15 8L12 11",
        "旋转" => "M13 5A6 6 0 1 0 14 10 M9 5H14V1",
        "缩放" => "M2 6V2H6 M10 14H14V10 M2 2L14 14",
        "贴地移动" => "M2 11Q8 7 14 11 M8 2V13 M5 10L8 13L11 10",
        "网格" => "M2 2H14V14H2Z M6 2V14 M10 2V14 M2 6H14 M2 10H14",
        "天空" => "M3 11A3 3 0 1 1 6 6A4 4 0 1 1 13 9Q13 13 9 13H5Q2 13 3 11",
        "开始" => "M4 2L13 8L4 14Z", "停止" => "M3 3H13V13H3Z",
        "生成" => "M1 14H15L10 6L7 10L4 7Z M13 1V5 M11 3H15",
        "雕刻" => "M2 13L4 8L11 1L15 5L8 12Z M2 13L1 15",
        "演化" => "M2 7A6 6 0 0 1 13 4 M14 1V5H10 M14 9A6 6 0 0 1 3 12 M2 15V11H6",
        "水文" => "M8 1C6 4 3 7 3 10A5 5 0 0 0 13 10C13 7 10 4 8 1Z",
        "地表" => "M1 12L5 7L8 10L12 3L15 7 M1 15H15",
        "工程" => "M2 14L11 5 M8 2L11 1L15 5L12 8Z M2 11L5 14",
        "分析" => "M2 1V14H15 M5 11V8 M9 11V5 M13 11V2",
        "撤销" => "M6 2L1 7L6 12 M1 7H10Q15 7 15 13",
        "重做" => "M10 2L15 7L10 12 M15 7H6Q1 7 1 13",
        "等高线" => "M1 4Q5 0 8 4T15 4 M1 8Q5 4 8 8T15 8 M1 12Q5 8 8 12T15 12",
        "晕渲" => "M8 4A4 4 0 1 0 8 12A4 4 0 1 0 8 4Z M8 1V2 M8 14V15 M1 8H2 M14 8H15 M3 3L4 4 M12 12L13 13 M3 13L4 12 M12 4L13 3",
        "控制域" => "M8 1L15 5L13 13L6 15L1 9L3 3Z M8 5A3 3 0 1 0 8 11A3 3 0 1 0 8 5Z",
        "A 槽" => "M2 14L8 2L14 14 M5 9H11",
        "B 槽" => "M4 2V14H9Q14 14 14 11Q14 8 9 8H4H9Q13 8 13 5Q13 2 9 2Z",
        "清除槽" => "M4 4L12 12 M12 4L4 12",
        "编组" or "新建组合" => "M2 2H10V10H2Z M6 6H14V14H6Z",
        "新建文件夹" => "M1 5H6L8 7H15V14H1Z M8 8V12 M6 10H10",
        "重命名目录" => "M2 13L3 9L11 1L15 5L7 13Z M2 15H14",
        "删除空目录" => "M3 4H13 M6 4V2H10V4 M4 4L5 14H11L12 4 M7 7V11 M9 7V11",
        "刷新" => "M13 5A6 6 0 1 0 14 10 M9 5H14V1",
        "资源管理" or "XYA" or "XYA 资产管理" => "M2 3H14V13H2Z M2 6H14 M6 6V13",
        "XYV 矢量与动画" => "M2 14L6 2L14 10Z M2 14L9 7",
        _ => "M8 2A6 6 0 1 0 8 14A6 6 0 1 0 8 2Z M8 5V9 M8 11V12"
    };
}