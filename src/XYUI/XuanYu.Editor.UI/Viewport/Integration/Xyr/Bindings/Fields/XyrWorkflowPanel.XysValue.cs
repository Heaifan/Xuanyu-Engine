using Avalonia.Controls;
using XuanYu.Runtime;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private Control BuildXysValue(XyrWorkflowStep step, XyrWorkflowInstruction instruction,
        XysField? field, bool inspector, Action changed)
    {
        bool read = step.InstructionId == "xys.read";
        var parameter = instruction.Parameters.Single(p => p.Id == (read ? "name" : "value"));
        var box = inspector ? new TextBox { Text = step.Arguments[parameter.Id], Height = 28, MinWidth = 0 } : InlineBox(step.Arguments[parameter.Id]);
        if (inspector) _firstInspectorField = box;
        var commit = BindCompactModelPort(step, parameter, box, changed, !inspector);
        Func<IReadOnlyList<string>> choices = read ? () => _draft.AssignedNames(instruction.Id) : () => _draft.AvailableVariables(step.Id);
        var value = XyrWorkflowChoice.Build(box, choices, () => Run(commit), read ? "新建变量" : null);
        if (read) return inspector ? InspectorField("输出变量", value) :
            BindingRow(BindingName("输出变量"), BindingOutput(), null, value);
        var formula = FormulaButton(() => OpenFormula(step.Id, box.Text ?? "",
            field is null ? null : field.Type.ValueType == typeof(bool), result => { box.Text = result; Run(commit); }), inspector ? 26 : 24);
        if (!inspector) return BindingRow(BindingName("写入值"), BindingSource(box, choices), formula, value);
        var expression = new Grid { ColumnDefinitions = new("26,*"), ColumnSpacing = EditorSpacing.Xs };
        expression.Children.Add(formula);
        Place(expression, value, 1);
        return InspectorField("写入值", expression);
    }
}