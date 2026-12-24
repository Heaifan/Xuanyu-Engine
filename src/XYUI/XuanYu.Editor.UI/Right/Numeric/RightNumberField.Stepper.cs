using Avalonia.Controls;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightNumberField
{
    private Border CreateStepper(Control surface, string unit) =>
        _frame = EditorNumericInput.CreateFrame(surface, unit,
            () => Step(-1), () => Step(1), _compact);

    private void Step(float direction)
    {
        FinishEdit();
        Apply(TransformNumber.Step(_value, _step, direction));
    }
}
