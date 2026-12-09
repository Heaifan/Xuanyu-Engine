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

    private static Control FormulaPreview(XylExperimentModelEntry item)
    {
        var equations = new StackPanel { Spacing = 5 };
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
        var scroll = new ScrollViewer { Content = equations, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        return new Border { Background = XylExperimentPalette.Model.Header, CornerRadius = EditorControlStyles.Radius,
            Padding = new Thickness(7, 5), Child = new StackPanel { Spacing = 3, Children = { caption, scroll } } };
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