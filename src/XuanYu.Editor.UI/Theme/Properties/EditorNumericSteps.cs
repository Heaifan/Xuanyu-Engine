using Avalonia.Controls;
using XuanYu.Editor.UI.Right;

namespace XuanYu.Editor.UI;

internal static class EditorNumericSteps
{
    internal static void Float(TextBox input, float step, double direction)
    {
        if (!TransformNumber.TryParse(input.Text, out float value)) return;
        float next = TransformNumber.Step(value, step, (float)direction);
        if (float.IsFinite(next)) input.Text = TransformNumber.Display(next);
    }
}
