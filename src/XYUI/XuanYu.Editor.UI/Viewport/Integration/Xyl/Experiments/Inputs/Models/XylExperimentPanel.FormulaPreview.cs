using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private static readonly FontFamily ExperimentMathFont = new("Cambria Math, STIX Two Math, DejaVu Serif");

    private static Control FormulaPreview(XylExperimentModelEntry item, bool inNode = false)
    {
        var equations = new StackPanel { Spacing = EditorSpacing.Sm };
        switch (item.Model)
        {
            case XylCompiledMathModel math:
                var aliases = math.Definition.References.Keys.ToHashSet(StringComparer.Ordinal);
                foreach (var formula in math.Definition.Formulas)
                    equations.Children.Add(Equation(formula, aliases));
                break;
            case XylCompiledModel basic:
                foreach (var formula in basic.Definition.Outputs)
                    equations.Children.Add(Equation(formula));
                break;
            case XylCompiledCompositeModel composite:
                foreach (var step in composite.Definition.Steps)
                {
                    if (step.InlineFormula is { } inline)
                    {
                        equations.Children.Add(Label(step.Name));
                        foreach (var formula in inline.Outputs) equations.Children.Add(Equation(formula));
                    }
                    else equations.Children.Add(Label("引用模型 · " + step.Name));
                }
                break;
        }
        if (equations.Children.Count == 0) equations.Children.Add(Label("无自由公式"));
        var caption = Label("公式 · 实验模型");
        caption.Foreground = XylExperimentPalette.Model.Accent; caption.FontWeight = FontWeight.SemiBold;
        var body = FormulaBody(equations, inNode);
        return new Border { Background = XylExperimentPalette.Model.Header, CornerRadius = EditorControlStyles.Radius,
            Padding = new Thickness(EditorSpacing.Md, EditorSpacing.Sm), Child = new StackPanel { Spacing = EditorSpacing.Micro, Children = { caption, body } } };
    }

    private static Control FormulaBody(StackPanel equations, bool inNode)
    {
        if (inNode)
        {
            equations.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            if (equations.DesiredSize.Width <= NodeWidth - 16) return equations;
        }
        var scroll = new ScrollViewer { Content = equations, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        // 节点在挂入画布之前确定高度，滚动模板此时可能还未完成测量。
        if (inNode) scroll.Height = Math.Ceiling(equations.DesiredSize.Height) + 20;
        return scroll;
    }

    private static Control Equation(XylModelOutput formula, IReadOnlySet<string>? aliases = null)
    {
        var expression = XylMathPreview.Parse(formula.Expression, aliases);
        var equation = new XylMathPreview(XylMathKind.Sequence, "",
            [new(XylMathKind.Text, formula.Name, []), new(XylMathKind.Text, " = ", []), expression]);
        var visual = EditorMathPreview.Build(equation, 17);
        ApplyExperimentMathTypography(visual);
        ToolTip.SetTip(visual, formula.Name + " = " + formula.Expression);
        return visual;
    }

    private static void ApplyExperimentMathTypography(Control control)
    {
        switch (control)
        {
            case TextBlock text:
                text.FontFamily = ExperimentMathFont;
                text.Foreground = EditorTheme.TextMain;
                if (text.Text is { Length: 1 } token && char.IsLetter(token[0])) text.FontStyle = FontStyle.Italic;
                break;
            case Panel panel:
                foreach (var child in panel.Children) ApplyExperimentMathTypography(child);
                break;
            case Border { Child: Control child }:
                ApplyExperimentMathTypography(child);
                break;
        }
    }
}