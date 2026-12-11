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
        var fields = new Grid { ColumnDefinitions = new("26,*,26"), ColumnSpacing = 3 };
        Func<string> current;
        if (XyrConditionText.TrySplit(source, out var lhs, out var op, out var rhs))
        {
            var left = InlineBox(lhs); var right = InlineBox(rhs);
            var relation = new ComboBox { ItemsSource = InlineOperators, SelectedIndex = Array.IndexOf(InlineOperators, op) };
            EditorSelectionStyles.ApplyCombo(relation); relation.Height = relation.MinHeight = 26;
            relation.Padding = new Thickness(3, 0);
            current = () => XyrConditionText.Compose(left.Text ?? "", InlineOperators[relation.SelectedIndex], right.Text ?? "");
            void Save() => CommitInline(step.Id, "condition", current());
            WireInline(left, step, line, row, Save); WireInline(right, step, line, row, Save);
            relation.SelectionChanged += (_, _) => { Select(step.Id, line, row, false); Save(); };
            var compare = new Grid { ColumnDefinitions = new("*,54,*"), ColumnSpacing = 3 };
            compare.Children.Add(XyrWorkflowChoice.Build(left, () => _draft.AvailableVariables(step.Id), Save));
            Place(compare, relation, 1);
            Place(compare, XyrWorkflowChoice.Build(right, () => _draft.AvailableVariables(step.Id), Save), 2);
            Place(fields, compare, 1);
        }
        else
        {
            var expression = InlineBox(source); current = () => expression.Text ?? "";
            void Save() => CommitInline(step.Id, "condition", current());
            WireInline(expression, step, line, row, Save);
            Place(fields, XyrWorkflowChoice.Build(expression, () => _draft.AvailableVariables(step.Id), Save), 1);
        }
        fields.Children.Add(FormulaButton(() =>
        {
            FlushInline(); Select(step.Id, line, row, false);
            OpenFormula(step.Id, current(), true, value => ApplyCondition(step.Id, value));
        }));
        var edit = new Button { Content = WorkflowGlyph("M3 13L4 9L11 2L14 5L7 12Z", 16) };
        EditorToolStyles.ApplyButton(edit); edit.Width = 26; edit.MinWidth = 0;
        edit.Height = edit.MinHeight = 26; edit.Padding = new Thickness(0);
        ToolTip.SetTip(edit, "配置条件 · 可视化或自由表达式");
        edit.Click += async (_, e) =>
        {
            e.Handled = true; FlushInline(); Select(step.Id, line, row, false);
            var value = await OpenConditionDialog(current(), line, step.Id);
            if (value is not null) ApplyCondition(step.Id, value);
        };
        Place(fields, edit, 2); return fields;
    }

    private void ApplyCondition(Guid id, string value)
    { CommitInline(id, "condition", value); RefreshEditor(); }
}