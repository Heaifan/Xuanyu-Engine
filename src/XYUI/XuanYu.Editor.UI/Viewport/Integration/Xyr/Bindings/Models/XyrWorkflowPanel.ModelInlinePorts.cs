using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private Control BuildCompactModelPorts(XyrWorkflowStep step, XyrWorkflowInstruction instruction, bool output)
    {
        var ports = instruction.Parameters.Where(p => instruction.IsVariableTarget(p) == output).ToArray();
        var color = output ? OutputColor : VariableColor;
        var body = new StackPanel { Spacing = EditorSpacing.Xs };
        var title = Text($"{(output ? "输出" : "输入")}（{ports.Length}）");
        title.Foreground = color; title.FontWeight = FontWeight.SemiBold; title.FontSize = 11;
        body.Children.Add(title);
        foreach (var port in ports) body.Children.Add(BuildCompactModelPort(step, instruction, port, output));
        if (ports.Length == 0) body.Children.Add(Hint("—"));
        return body;
    }

    private Control BuildCompactModelPort(XyrWorkflowStep step, XyrWorkflowInstruction instruction,
        XyrWorkflowParameter port, bool output)
    {
        var box = InlineBox(step.Arguments[port.Id]);
        var name = BindingName(port.DisplayName, port.Help);
        var commit = BindCompactModelPort(step, port, box);
        Control? formula = output ? null : FormulaButton(() => OpenFormula(step.Id, box.Text ?? "", port.ExpectedBoolean,
            value => { box.Text = value; Run(commit); }), 24);
        Func<IReadOnlyList<string>> choices = output ? () => _draft.AssignedNames(instruction.Id) :
            () => _draft.AvailableVariables(step.Id);
        var value = XyrWorkflowChoice.Build(box, choices, () => Run(commit), output ? "新建变量" : null);
        ToolTip.SetTip(box, port.Help + (output ? "" : "；模型默认值：" + port.DefaultValue));
        return BindingRow(name, output ? BindingOutput() : BindingSource(box, choices, port.DefaultValue), formula, value);
    }

    private Action BindCompactModelPort(XyrWorkflowStep step, XyrWorkflowParameter port, TextBox box, Action? changed = null, bool refreshInspector = true)
    {
        var draft = _draft; string accepted = step.Arguments[port.Id];
        bool Dirty() => (box.Text ?? "") != accepted;
        void Commit()
        {
            if (!Dirty() || !ReferenceEquals(draft, _draft) || !draft.Has(step.Id)) return;
            RequireSourceClean();
            var args = new Dictionary<string, string>(draft.Find(step.Id).Step.Arguments, StringComparer.Ordinal);
            args[port.Id] = box.Text ?? "";
            draft.SetArguments(step.Id, args); accepted = args[port.Id];
            RefreshAssetHeading();
            changed?.Invoke();
            if (refreshInspector && _selected == step.Id) RefreshInspector();
        }
        Action commit = Commit;
        box.GotFocus += (_, _) =>
        {
            if (_rowViews.TryGetValue(step.Id, out var view)) Select(step.Id, view.Item2, view.Item1, false);
            _flushInline = commit; _inlineDirty = Dirty;
        };
        box.LostFocus += (_, _) =>
        {
            Run(commit);
            if (ReferenceEquals(_flushInline, commit)) { _flushInline = null; _inlineDirty = null; }
        };
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; Run(commit); }
            else if (e.Key == Key.Escape) { e.Handled = true; box.Text = accepted; }
        };
        return commit;
    }

}