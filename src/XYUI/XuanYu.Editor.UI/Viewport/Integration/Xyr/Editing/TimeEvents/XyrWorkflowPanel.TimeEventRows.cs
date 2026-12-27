using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private readonly HashSet<Guid> _expandedTimeEvents = [];

    private Control BuildTimeEventRow(Grid row, Border border, XyrWorkflowStep step,
        XyrWorkflowInstruction instruction, int depth)
    {
        var caption = Text(Summary(step, instruction)); caption.Foreground = TimeEventColor;
        caption.TextTrimming = TextTrimming.CharacterEllipsis;
        var arrow = new ContentControl { VerticalContentAlignment = VerticalAlignment.Center };
        var toggle = XyrWorkflowChoice.Summary(caption, arrow);
        var detail = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        void Expand(bool expanded)
        {
            if (expanded)
            {
                _expandedTimeEvents.Add(step.Id);
                var body = new StackPanel { Spacing = EditorSpacing.Xs };
                foreach (var port in instruction.Parameters)
                    body.Children.Add(BuildTimeEventPort(_draft.Find(step.Id).Step, instruction, port,
                        () => caption.Text = Summary(_draft.Find(step.Id).Step, instruction)));
                detail.Content = new Border { Child = body, BorderBrush = TimeEventColor,
                    BorderThickness = new Thickness(1, 0, 0, 0), Margin = BindingDetailsMargin(depth),
                    Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro) };
            }
            else { _expandedTimeEvents.Remove(step.Id); detail.Content = null; }
            detail.IsVisible = expanded;
            arrow.Content = expanded ? WorkflowGlyph("M3 10L8 5L13 10") : XyrWorkflowChoice.Arrow();
        }
        Expand(_expandedTimeEvents.Contains(step.Id));
        toggle.Click += (_, _) => Run(() => { FlushInline(); Expand(!detail.IsVisible); });
        Place(row, toggle, 5);
        return new StackPanel { Spacing = EditorSpacing.Micro, Children = { border, detail } };
    }

    private Control BuildTimeEventPort(XyrWorkflowStep step, XyrWorkflowInstruction instruction,
        XyrWorkflowParameter port, Action changed)
    {
        var box = InlineBox(step.Arguments[port.Id]);
        var commit = BindCompactModelPort(step, port, box, changed);
        bool output = instruction.IsVariableTarget(port);
        bool expression = port.Kind == XyrWorkflowParameterKind.Expression;
        Func<IReadOnlyList<string>> choices = output ? () => _draft.AssignedNames(instruction.Id) :
            () => _draft.AvailableVariables(step.Id);
        Control value = output || expression ? XyrWorkflowChoice.Build(box, choices, () => Run(commit),
            output ? "新建变量" : null) : box;
        value = NumericTimeEventPort(instruction, port, box, value, () => Run(commit));
        Control? formula = expression ? FormulaButton(() => OpenFormula(step.Id, box.Text ?? "", port.ExpectedBoolean,
            source => { box.Text = source; Run(commit); }), 24) : null;
        if (port.Id is "periodTicks" or "delayTicks") value = BuildTickConversion(box, value, commit);
        return BindingRow(BindingName(port.DisplayName, port.Help), output ? BindingOutput() :
            expression ? BindingSource(box, choices, port.DefaultValue) : null, formula, value);
    }

    private static Geometry TimeEventIcon(string id) => EditorSvgGeometry.Parse(id switch
    {
        "time.now" => "M8 1A7 7 0 1 0 8 15A7 7 0 1 0 8 1 M8 4V8L11 10",
        "time.delta" => "M2 3H14 M2 13H14 M4 3L12 13 M12 3L4 13",
        "event.publish" => "M2 8H14 M10 4L14 8L10 12 M2 3V13",
        "event.schedule" => "M8 1A7 7 0 1 0 8 15A7 7 0 1 0 8 1 M8 4V8H12",
        "event.cancel" => "M2 2H14V14H2Z M5 5L11 11 M11 5L5 11",
        XyrPeriodicTrigger.InstructionId => "M3 6A5 5 0 0 1 13 6 M13 2V6H9 M13 10A5 5 0 0 1 3 10 M3 14V10H7",
        _ => "M9 1L3 9H7L6 15L13 6H9Z"
    });
}