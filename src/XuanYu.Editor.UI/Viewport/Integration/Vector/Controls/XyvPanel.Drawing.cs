using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Dictionary<XyvTool, Button> _toolButtons = [];

    private void BuildDrawingTools()
    {
        foreach (var (tool, label) in new[] { (XyvTool.Select, "选择"), (XyvTool.Rectangle, "矩形"),
            (XyvTool.Circle, "圆形"), (XyvTool.Line, "直线"), (XyvTool.Move, "平移"),
            (XyvTool.Rotate, "旋转"), (XyvTool.Scale, "缩放"),
            (XyvTool.Nodes,"节点"),(XyvTool.Pen,"钢笔"),(XyvTool.Pivot,"轴心") })
        {
            var button = DrawingButton(label, ToolPath(tool));
            ToolTip.SetTip(button, tool switch
            {
                XyvTool.Move => "平移 (G)", XyvTool.Rotate => "旋转 (R)",
                XyvTool.Scale => "缩放 (S)", _ => label
            });
            button.Click += (_, _) => Run(() =>
            {
                if (XyvObjectGesture.IsDrawing(tool)) InsertShape(tool);
                else { _canvas.SetTool(tool); _canvas.Focus(); }
            });
            _drawing.Children.Add(button); _toolButtons.Add(tool, button);
        }
        foreach (string name in new[] { "文字" })
        {
            var button = DrawingButton(name, name == "路径" ? "M2 14 C2 2 14 14 14 2 M2 12 V16 M12 2 H16" : "M2 3 H14 M8 3 V14 M5 14 H11");
            button.IsEnabled = false;
            PaintDrawingButton(button, false); _drawing.Children.Add(button);
        }
        PaintTools(XyvTool.Select);
    }

    private void PaintTools(XyvTool tool)
    {
        foreach (var (key, button) in _toolButtons) PaintDrawingButton(button, key == tool);
    }

    private static Button DrawingButton(string label, string path)
    {
        var row = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2,
            Children = { new Path { Data = StreamGeometry.Parse(path), Width = 20, Height = 20,
                Stretch = Stretch.Uniform, StrokeThickness = 1.5, Stroke = EditorTheme.TextSub,
                Fill = Brushes.Transparent, VerticalAlignment = VerticalAlignment.Center },
                new TextBlock { Text = label, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center } } };
        var button = new Button { Content = row };
        StyleButton(button); button.Padding = new Thickness(2, 2); button.Height = 43;
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        return button;
    }

    private static void PaintDrawingButton(Button button, bool active)
    {
        TopToolRow.Paint(button, active);
        var row = (StackPanel)button.Content!;
        var brush = !button.IsEnabled ? EditorTheme.TextMuted : active ? EditorTheme.Accent : EditorTheme.TextSub;
        ((Path)row.Children[0]).Stroke = brush;
        ((TextBlock)row.Children[1]).Foreground = brush;
    }

    private static string ToolPath(XyvTool tool) => tool switch
    {
        XyvTool.Select => "M2 1 L13 9 L8 10 L10 15 L7 16 L5 11 L2 14 Z",
        XyvTool.Rectangle => "M2 3 H14 V13 H2 Z", XyvTool.Circle => "M8 1 A7 7 0 1 1 8 15 A7 7 0 1 1 8 1 Z",
        XyvTool.Line => "M2 14 L14 2", XyvTool.Move => "M8 1 V15 M1 8 H15 M5 4 L8 1 L11 4 M5 12 L8 15 L11 12 M4 5 L1 8 L4 11 M12 5 L15 8 L12 11",
        XyvTool.Rotate => "M13 5 A6 6 0 1 0 14 10 M9 5 H14 V0",
        XyvTool.Nodes => "M2 2 H5 V5 H2 Z M5 5 L12 12 M11 11 H15 V15 H11 Z",
        XyvTool.Pen => "M2 14 L6 3 L14 11 L2 14 Z M2 14 L9 7",
        XyvTool.Pivot => "M8 1 V15 M1 8 H15 M5 5 H11 V11 H5 Z",
        _ => "M2 6 V2 H6 M10 14 H14 V10 M2 2 L14 14"
    };
}