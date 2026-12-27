using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private static readonly string[] InlineOperators = [">", "<", "==", "!=", ">=", "<="];

    private Control BuildCondition(XyrWorkflowStep step, int line, Border row)
    {
        string source = step.Arguments["condition"];
        var fields = new Grid { ColumnDefinitions = new("*,26"), ColumnSpacing = EditorSpacing.Xs };
        Func<string> current;
        Control name, value, sourceIcon;
        Func<IReadOnlyList<string>> choices = () => _draft.AvailableVariables(step.Id);
        if (XyrConditionText.TrySplit(source, out var lhs, out var op, out var rhs))
        {
            var left = InlineBox(lhs); var right = InlineBox(rhs);
            var relation = InlineBox(op);
            current = () => XyrConditionText.Compose(left.Text ?? "", relation.Text ?? op, right.Text ?? "");
            void Save() => CommitInline(step.Id, "condition", current());
            WireInline(left, step, line, row, Save); WireInline(right, step, line, row, Save);
            var symbol = XyrWorkflowChoice.BuildSelection(relation, () => InlineOperators.Select(item =>
                (item, (Action)(() => { Select(step.Id, line, row, false); relation.Text = item; Save(); }))));
            name = XyrWorkflowChoice.Build(left, choices, Save);
            sourceIcon = BindingSource(right, choices);
            var compare = new Grid { ColumnDefinitions = new("52,*"), ColumnSpacing = EditorSpacing.Xs };
            compare.Children.Add(symbol); Place(compare, XyrWorkflowChoice.Build(right, choices, Save), 1);
            value = compare;
        }
        else
        {
            var expression = InlineBox(source); current = () => expression.Text ?? "";
            void Save() => CommitInline(step.Id, "condition", current());
            WireInline(expression, step, line, row, Save);
            name = BindingName("条件"); sourceIcon = BindingSource(expression, choices);
            value = XyrWorkflowChoice.Build(expression, choices, Save);
        }
        var formula = FormulaButton(() =>
        {
            FlushInline(); Select(step.Id, line, row, false);
            OpenFormula(step.Id, current(), true, result => ApplyCondition(step.Id, result));
        }, 24);
        fields.Children.Add(BindingRow(name, sourceIcon, formula, value, inline: true));
        var edit = new Button { Content = WorkflowGlyph("M3 13L4 9L11 2L14 5L7 12Z", 16) };
        EditorToolStyles.ApplyButton(edit); edit.Width = 26; edit.MinWidth = 0;
        edit.Height = edit.MinHeight = 24; edit.Padding = new Thickness(0);
        ToolTip.SetTip(edit, "配置条件 · 可视化或自由表达式");
        edit.Click += async (_, e) =>
        {
            e.Handled = true; FlushInline(); Select(step.Id, line, row, false);
            var result = await OpenConditionDialog(current(), line, step.Id);
            if (result is not null) ApplyCondition(step.Id, result);
        };
        Place(fields, edit, 1); return fields;
    }

    private void ApplyCondition(Guid id, string value)
    { CommitInline(id, "condition", value); RefreshEditor(); }
}