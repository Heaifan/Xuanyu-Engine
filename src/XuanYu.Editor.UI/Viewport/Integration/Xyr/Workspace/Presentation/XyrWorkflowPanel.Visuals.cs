using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private static readonly IBrush VariableColor = new SolidColorBrush(Color.Parse("#2868B2")),
        BranchColor = new SolidColorBrush(Color.Parse("#BA8B36")), OutputColor = new SolidColorBrush(Color.Parse("#258B66"));
    private static readonly IBrush TimeEventColor = new SolidColorBrush(Color.Parse("#C58A32"));
    private static readonly IBrush ModelColor = new SolidColorBrush(Color.Parse("#8056AE"));
    private static readonly IBrush WorkflowRowBorder = new SolidColorBrush(Color.Parse("#B9C4D1"));
    private static readonly Geometry VariableIcon = Geometry.Parse("M9 3H2V14H13V8 M7 10L8 7L13 2L15 4L10 9Z"),
        BranchIcon = Geometry.Parse("M8 1L13 5L8 9L3 5Z M8 9V12 M3 15V12H13V15"), OutputIcon = Geometry.Parse("M7 2H2V14H7 M6 8H15 M11 4L15 8L11 12"),
        AbsoluteIcon = Geometry.Parse("M2 1V15 M14 1V15 M5 5L11 11 M5 11L11 5"),
        ModelIcon = Geometry.Parse("M5.5 1H4Q2.8 1 2.5 3L1 13Q0.8 15 0 15 M0.5 6H5.5 M8 2Q5.5 8 8 14 M13 2Q15.5 8 13 14 M8.5 5L12.5 11 M12.5 5L8.5 11"),
        XysReadIcon = Geometry.Parse("M2 3H10V13H2Z M5 8H15 M11 4L15 8L11 12"),
        XysWriteIcon = Geometry.Parse("M6 3H14V13H6Z M1 8H11 M7 4L11 8L7 12"),
        GenericIcon = Geometry.Parse("M2 2H14V14H2Z M5 8H11");
    private static Control WorkflowGlyph(string geometry, double size = 12) => new Path
    {
        Data = Geometry.Parse(geometry), Stroke = EditorTheme.TextSub, StrokeThickness = 1.5,
        Width = size, Height = size, Stretch = Stretch.Uniform,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false
    };
    private static Control WorkflowDots(bool grip)
    {
        var canvas = new Canvas { Width = 16, Height = 16, IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var points = grip ? new (double X, double Y)[] { (5,3), (5,8), (5,13), (10,3), (10,8), (10,13) }
            : new (double X, double Y)[] { (3,8), (8,8), (13,8) };
        double radius = grip ? 1.1 : 1.4;
        foreach (var (x, y) in points)
        {
            var dot = new Avalonia.Controls.Shapes.Ellipse { Width = radius * 2, Height = radius * 2, Fill = EditorTheme.TextSub };
            Canvas.SetLeft(dot, x - radius); Canvas.SetTop(dot, y - radius); canvas.Children.Add(dot);
        }
        return canvas;
    }
    private IBrush InstructionColor(string id) => _registry.Get(id).Category switch
    { "变量与数据" or "数学" => VariableColor, "流程控制" => BranchColor, "输出与诊断" or "实体数据" => OutputColor, "数学模型" => ModelColor, XyrTimeEventInstructions.Category => TimeEventColor, _ => EditorTheme.TextSub };
    private Control InstructionIcon(string id) => new Path
    {
        Data = _registry.Get(id).Category == XyrTimeEventInstructions.Category ? TimeEventIcon(id) : id == "xys.read" ? XysReadIcon : id == "xys.write" ? XysWriteIcon :
            _registry.Get(id).ModelInfo is not null ? ModelIcon : _registry.Get(id).EditorKind switch
        {
            XyrWorkflowEditorKind.Variable => VariableIcon, XyrWorkflowEditorKind.Condition => BranchIcon,
            XyrWorkflowEditorKind.Output => OutputIcon, XyrWorkflowEditorKind.Absolute => AbsoluteIcon, _ => GenericIcon
        },
        Stroke = InstructionColor(id), StrokeThickness = 1.5, Stretch = Stretch.Uniform,
        Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
        IsHitTestVisible = false
    };
    private static string Summary(XyrWorkflowStep step, XyrWorkflowInstruction instruction) =>
        string.Join(" · ", instruction.Parameters.Select(p => step.Arguments[p.Id]));
    private static TextBlock Text(string value) => new() { Text = value, Foreground = EditorTheme.TextMain,
        FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
    private static TextBlock Hint(string value) => new() { Text = value, Foreground = EditorTheme.TextSub,
        FontSize = 11, TextWrapping = TextWrapping.Wrap };
    internal static void ConfigureWorkflowTool(Button button, string label, string geometry) =>
        EditorToolStyles.Configure(button, label, geometry);
}