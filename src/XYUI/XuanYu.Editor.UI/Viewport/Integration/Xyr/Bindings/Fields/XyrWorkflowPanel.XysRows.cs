using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private readonly HashSet<Guid> _expandedXys = [];

    private Control BuildXysRow(Grid row, Border border, XyrWorkflowStep step, XyrWorkflowInstruction instruction, int depth)
    {
        var caption = Text(XysSummary(step, instruction)); caption.Foreground = OutputColor;
        caption.TextTrimming = TextTrimming.CharacterEllipsis;
        var arrow = new ContentControl { VerticalContentAlignment = VerticalAlignment.Center };
        var toggle = XyrWorkflowChoice.Summary(caption, arrow);
        var detail = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        void UpdateSummary() => caption.Text = XysSummary(_draft.Find(step.Id).Step, instruction);
        void Expand(bool expanded)
        {
            if (expanded)
            {
                _expandedXys.Add(step.Id);
                detail.Content = new Border { Child = BuildXysEditor(_draft.Find(step.Id).Step, instruction, false, UpdateSummary),
                    BorderBrush = OutputColor, BorderThickness = new Thickness(1, 0, 0, 0),
                    Margin = BindingDetailsMargin(depth), Padding = new Thickness(EditorSpacing.Sm, EditorSpacing.Micro) };
            }
            else { _expandedXys.Remove(step.Id); detail.Content = null; }
            detail.IsVisible = expanded;
            arrow.Content = expanded ? WorkflowGlyph("M3 10L8 5L13 10") : XyrWorkflowChoice.Arrow();
        }
        Expand(_expandedXys.Contains(step.Id));
        toggle.Click += (_, _) => Run(() => { FlushInline(); Expand(!detail.IsVisible); });
        Place(row, toggle, 5);
        return new StackPanel { Spacing = EditorSpacing.Micro, Children = { border, detail } };
    }

    private string XysSummary(XyrWorkflowStep step, XyrWorkflowInstruction instruction)
    {
        var args = step.Arguments;
        string entity = Guid.TryParse(args["entity"], out var id)
            ? _entities().FirstOrDefault(e => e.Id == id).Name ?? "实体不可用"
            : "选择实体";
        string component = args["component"], field = args["field"];
        if (instruction.XysComponents!.TryGetValue(component, out var definition))
        {
            component = definition.Name;
            if (definition.Fields.TryGetValue(field, out var property)) field = property.Name;
        }
        string source = $"{entity}.{(component.Length == 0 ? "组件" : component)}.{(field.Length == 0 ? "字段" : field)}";
        return step.InstructionId == "xys.read" ? $"{source} → {args["name"]}" : $"{args["value"]} → {source}";
    }

    private void BuildXysInspector(XyrWorkflowStep step, XyrWorkflowInstruction instruction)
    {
        var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding, EditorSpacing.Xs) };
        body.Children.Add(BuildXysEditor(step, instruction, true, RefreshRows));
        var comment = new TextBox { Text = step.Comment ?? "", PlaceholderText = "可选" };
        _commentField = comment;
        body.Children.Add(InspectorField("注释", comment));
        var apply = new Button { HorizontalAlignment = HorizontalAlignment.Right };
        EditorToolStyles.Configure(apply, "应用注释", "M1 1H15V15H1Z M4 8L7 11L12 5");
        void ApplyComment() { RequireSourceClean(); _draft.SetComment(step.Id, comment.Text); RefreshEditor(); }
        apply.Click += (_, _) => Run(ApplyComment);
        comment.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { e.Handled = true; Run(ApplyComment); } };
        body.Children.Add(apply);
        body.Children.Add(Hint("实体 GUID 和组件、属性 ID 保存在 JSON 中。试运行只修改隔离世界。"));
        _inspector.Children.Add(InspectorGroup("字段绑定", body));
    }
}