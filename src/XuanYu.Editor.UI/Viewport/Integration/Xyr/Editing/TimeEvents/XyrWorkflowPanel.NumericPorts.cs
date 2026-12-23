using Avalonia.Controls;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private static Control NumericTimeEventPort(XyrWorkflowInstruction instruction,
        XyrWorkflowParameter port, TextBox box, Control fallback, Action? commit)
    {
        if (instruction.Id != XyrPeriodicTrigger.InstructionId) return fallback;
        return port.Id switch
        {
            "periodTicks" => EditorNumericInput.Wrap(box,
                d => EditorNumericSteps.Integer(box, 1, int.MaxValue, d), "Tick", commit),
            "order" => EditorNumericInput.Wrap(box,
                d => EditorNumericSteps.Integer(box, int.MinValue, int.MaxValue, d), "", commit),
            _ => fallback
        };
    }
}
