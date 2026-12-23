using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using SvgPath = Avalonia.Controls.Shapes.Path;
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
        PaintTools(XyvTool.Select);
    }

    private void PaintTools(XyvTool tool)
    {
        foreach (var (key, button) in _toolButtons) PaintDrawingButton(button, key == tool);
    }

    private static Button DrawingButton(string label, string path)
    {
        var button = new Button();
        TopToolRow.ConfigureCompactTool(button, label, path);
        var content = (StackPanel)button.Content!;
        content.Children[1].IsVisible = false;
        var icon = (SvgPath)content.Children[0];
        icon.Width = icon.Height = 20;
        button.Width = button.Height = 32; button.MinHeight = 32; button.Padding = new Thickness(0);
        button.HorizontalAlignment = HorizontalAlignment.Center;
        return button;
    }

    private static void PaintDrawingButton(Button button, bool active) => TopToolRow.Paint(button, active);

    private static string ToolPath(XyvTool tool) => tool switch
    {
        XyvTool.Select => TopToolRow.IconPath("选择"),
        XyvTool.Rectangle => "M2 3 H14 V13 H2 Z", XyvTool.Circle => "M8 1 A7 7 0 1 1 8 15 A7 7 0 1 1 8 1 Z",
        XyvTool.Line => "M2 14 L14 2", XyvTool.Move => TopToolRow.IconPath("平移"),
        XyvTool.Rotate => TopToolRow.IconPath("旋转"),
        XyvTool.Scale => TopToolRow.IconPath("缩放"),
        XyvTool.Nodes => "M2 2 H5 V5 H2 Z M5 5 L12 12 M11 11 H15 V15 H11 Z",
        XyvTool.Pen => "M2 14 L6 3 L14 11 L2 14 Z M2 14 L9 7",
        XyvTool.Pivot => "M8 1 V15 M1 8 H15 M5 5 H11 V11 H5 Z",
        _ => "M2 6 V2 H6 M10 14 H14 V10 M2 2 L14 14"
    };
}