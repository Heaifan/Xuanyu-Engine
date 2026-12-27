using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private readonly HashSet<Guid> _expandedModels = [];

    private Control BuildModelRow(Grid row, Border border, XyrWorkflowStep step, XyrWorkflowInstruction instruction, int depth)
    {
        var model = instruction.ModelInfo!;
        var caption = Text(model.FormulaSummary); caption.Foreground = ModelColor;
        caption.TextTrimming = TextTrimming.CharacterEllipsis;
        var arrow = new ContentControl { VerticalContentAlignment = VerticalAlignment.Center };
        var toggle = XyrWorkflowChoice.Summary(caption, arrow);
        ToolTip.SetTip(toggle, model.FormulaSummary + "；展开查看原公式并编辑绑定，双击积木进入详细检查器。");
        var detail = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        void SetExpanded(bool expanded)
        {
            if (expanded)
            {
                _expandedModels.Add(step.Id);
                detail.Content = BuildModelRowDetails(step, instruction, depth);
            }
            else { _expandedModels.Remove(step.Id); detail.Content = null; }
            detail.IsVisible = expanded;
            arrow.Content = expanded ? WorkflowGlyph("M3 10L8 5L13 10") : XyrWorkflowChoice.Arrow();
        }
        SetExpanded(_expandedModels.Contains(step.Id));
        toggle.Click += (_, _) => Run(() => { FlushInline(); SetExpanded(!detail.IsVisible); });
        Place(row, toggle, 5);
        return new StackPanel { Spacing = EditorSpacing.Micro, Children = { border, detail } };
    }

    private Control BuildModelRowDetails(XyrWorkflowStep step, XyrWorkflowInstruction instruction, int depth)
    {
        var model = instruction.ModelInfo!;
        var body = new StackPanel { Spacing = EditorSpacing.Xs };
        if (model.Formulas.Count == 1 && model.References.Count == 0)
            body.Children.Add(ModelRowLine("原公式", model.Formulas[0], ModelColor));
        else
        {
            var formulas = new StackPanel { Spacing = EditorSpacing.Xs };
            foreach (string formula in model.Formulas)
                formulas.Children.Add(ModelRowLine("原公式", formula, ModelColor));
            foreach (string reference in model.References)
                formulas.Children.Add(ModelRowLine("模型关系", reference, ModelColor));
            if (model.Formulas.Count == 0 && model.References.Count == 0)
                formulas.Children.Add(Hint("无可展示的原始公式。"));
            body.Children.Add(InspectorGroup($"模型公式（{model.Formulas.Count}）", formulas));
        }
        body.Children.Add(BuildCompactModelPorts(step, instruction, false));
        body.Children.Add(new Border { Height = 1, Background = EditorTheme.Border });
        body.Children.Add(BuildCompactModelPorts(step, instruction, true));
        return new Border { Child = body, BorderBrush = ModelColor, BorderThickness = new Thickness(1, 0, 0, 0),
            Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro), Margin = BindingDetailsMargin(depth) };
    }

    private static Control ModelRowLine(string label, string value, IBrush color)
    {
        var row = new Grid { ColumnDefinitions = new("60,*"), ColumnSpacing = EditorSpacing.Xs };
        var caption = Hint(label); caption.VerticalAlignment = VerticalAlignment.Top;
        var text = Text(value); text.FontSize = 12; text.Foreground = color;
        text.TextWrapping = TextWrapping.Wrap; text.VerticalAlignment = VerticalAlignment.Top;
        row.Children.Add(caption); Place(row, text, 1);
        return row;
    }
}