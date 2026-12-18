using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private Action? _flushInline;
    private Func<bool>? _inlineDirty;
    private void FlushInline() => _flushInline?.Invoke();

    private Control BuildAssignment(XyrWorkflowStep step, int line, Border row)
    {
        var instruction = _registry.Get(step.InstructionId);
        var expression = instruction.Parameters.Single(p => p.Id == "value");
        var name = InlineBox(step.Arguments["name"]);
        var value = InlineBox(step.Arguments["value"]);
        ToolTip.SetTip(value, expression.Help);
        ToolTip.SetTip(name, instruction.Parameters.Single(p => p.Id == "name").Help);
        void SaveName() => CommitInline(step.Id, "name", name.Text ?? "");
        void SaveValue() => CommitInline(step.Id, "value", value.Text ?? "");
        WireInline(name, step, line, row, SaveName);
        WireInline(value, step, line, row, SaveValue);
        var names = XyrWorkflowChoice.Build(name, () => _draft.AssignedNames(step.InstructionId), SaveName,
            instruction.WritesVariable ? "＋ 新建变量" : "＋ 新建输出名称");
        Func<IReadOnlyList<string>> choices = () => _draft.AvailableVariables(step.Id);
        var formula = FormulaButton(() =>
        {
            Select(step.Id, line, row, false);
            OpenFormula(step.Id, value.Text ?? "", expression.ExpectedBoolean, source => { value.Text = source; SaveValue(); });
        }, 24);
        return BindingRow(names, BindingSource(value, choices), formula,
            XyrWorkflowChoice.Build(value, choices, SaveValue), inline: true);
    }

    private static TextBox InlineBox(string value) => new() { Text = value, Height = 24, MinHeight = 0,
        MinWidth = 0, Padding = new Thickness(4, 0), FontSize = 12, VerticalContentAlignment = VerticalAlignment.Center };

    private void WireInline(TextBox field, XyrWorkflowStep step, int line, Border row, Action commit)
    {
        string original = field.Text ?? "";
        void Flush() { if (field.Text != original) { commit(); original = field.Text ?? ""; } }
        Action flush = Flush;
        field.GotFocus += (_, _) =>
        {
            original = field.Text ?? ""; _flushInline = flush; _inlineDirty = () => field.Text != original;
            Select(step.Id, line, row, false);
        };
        field.LostFocus += (_, _) =>
        {
            Flush();
            if (ReferenceEquals(_flushInline, flush)) { _flushInline = null; _inlineDirty = null; }
        };
        field.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; Flush(); _rows.Focus(); }
            else if (e.Key == Key.Escape) { e.Handled = true; field.Text = original; _rows.Focus(); }
        };
    }

    private void CommitInline(Guid id, string key, string value)
    {
        if (!_draft.Has(id)) return;
        var step = _draft.Find(id).Step;
        if (step.Arguments[key] == value) return;
        var args = new Dictionary<string, string>(step.Arguments, StringComparer.Ordinal) { [key] = value };
        _draft.SetArguments(id, args); RefreshAssetHeading();
        if (_selected == id) RefreshInspector();
        Notice("已更新指令参数。");
    }

    private static Button FormulaButton(Action open, double width = 26)
    {
        var button = new Button { Content = "ƒx" }; EditorToolStyles.ApplyButton(button);
        button.Width = width; button.Height = button.MinHeight = 24; button.MinWidth = 0;
        button.Padding = new Thickness(0); button.Foreground = VariableColor;
        button.FontSize = 13; button.FontStyle = FontStyle.Italic;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        button.VerticalContentAlignment = VerticalAlignment.Center;
        ToolTip.SetTip(button, "打开 XYL 公式编辑器");
        button.Click += (_, e) => { e.Handled = true; open(); }; return button;
    }
}