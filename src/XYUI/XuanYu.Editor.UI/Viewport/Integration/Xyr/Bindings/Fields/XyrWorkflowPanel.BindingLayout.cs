using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private static Grid BindingRow(Control name, Control? source, Control? formula, Control value, bool inline = false)
    {
        var row = new Grid { ColumnDefinitions = new(inline ? "100,16,24,*" : "64,16,24,*"),
            ColumnSpacing = EditorSpacing.Xs, MinHeight = 24 };
        row.Children.Add(name);
        if (source is not null) Place(row, source, 1);
        if (formula is not null) Place(row, formula, 2);
        Place(row, value, 3);
        return row;
    }

    private static TextBlock BindingName(string name, string? help = null)
    {
        var label = Text(name); label.FontSize = 12;
        label.HorizontalAlignment = HorizontalAlignment.Stretch; label.TextAlignment = TextAlignment.Right;
        label.TextWrapping = TextWrapping.NoWrap; label.TextTrimming = TextTrimming.CharacterEllipsis;
        ToolTip.SetTip(label, string.IsNullOrEmpty(help) ? name : name + "\n" + help);
        return label;
    }

    private Thickness BindingDetailsMargin(int depth) => new(14 + (_visibleDepth - depth) * 16, 0, 0, EditorSpacing.Micro);

    private static Control BindingOutput()
    {
        var icon = (Path)WorkflowGlyph("M1 5H13 M9 1L13 5L9 9", 12);
        icon.Width = 12; icon.Height = 9; icon.Stroke = OutputColor; icon.StrokeThickness = 1.5;
        icon.StrokeLineCap = PenLineCap.Round; icon.StrokeJoin = PenLineJoin.Round;
        var host = new Border { Child = icon, Background = Brushes.Transparent };
        ToolTip.SetTip(host, "写入目标"); return host;
    }

    private static Control BindingSource(TextBox box, Func<IReadOnlyList<string>> choices, string? defaultValue = null)
    {
        var label = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        void Update()
        {
            string value = box.Text ?? "";
            bool constant = IsModelConstant(value, false) || IsModelConstant(value, true);
            bool variable = !constant && choices().Contains(value, StringComparer.Ordinal);
            label.Child = EditorIconGlyphs.Create(variable ? EditorIconPaths.Variable : constant ? EditorIconPaths.Constant : EditorIconPaths.Formula, 14, VariableColor);
            ToolTip.SetTip(label, value == defaultValue ? "与模型当前默认值一致（非动态绑定）" :
                variable ? "工作流变量" : constant ? "固定值" : "数学表达式");
        }
        void OnTextChanged(object? sender, TextChangedEventArgs e) => Update();
        Update();
        // TextChanged 可能在工作流视图替换后才派发。
        box.AttachedToVisualTree += (_, _) =>
        {
            Update();
            box.TextChanged += OnTextChanged;
        };
        box.DetachedFromVisualTree += (_, _) => box.TextChanged -= OnTextChanged;
        return label;
    }
}