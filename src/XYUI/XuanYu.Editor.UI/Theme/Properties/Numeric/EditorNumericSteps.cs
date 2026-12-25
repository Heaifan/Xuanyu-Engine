using Avalonia.Controls;
using System.Globalization;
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
    internal static void Double(TextBox input, double step, double direction)
    {
        if (!double.TryParse(input.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)) return;
        double next = value + step * direction;
        if (decimal.TryParse(input.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal exact) &&
            decimal.TryParse(step.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal increment) &&
            decimal.TryParse(direction.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal count) &&
            (double)exact == value && (double)increment == step && (double)count == direction)
        {
            try { next = (double)(exact + increment * count); }
            catch (OverflowException) { /* Preserve the Float64 range beyond decimal. */ }
        }
        if (double.IsFinite(next)) input.Text = next.ToString("R", CultureInfo.InvariantCulture);
    }

    internal static void Integer(TextBox input, long min, long max, double direction)
    {
        if (!long.TryParse(input.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value)) return;
        decimal delta = Math.Sign(direction) * Math.Max(1m, decimal.Truncate((decimal)Math.Abs(direction)));
        input.Text = Math.Clamp((decimal)value + delta, min, max).ToString(CultureInfo.InvariantCulture);
    }

    internal static Control Typed(TextBox input, string? type, string unit, Action? commit)
    {
        return type switch
        {
            "Int32" => EditorNumericInput.Wrap(input, d => Integer(input, int.MinValue, int.MaxValue, d), unit, commit),
            "Int64" => EditorNumericInput.Wrap(input, d => Integer(input, long.MinValue, long.MaxValue, d), unit, commit),
            "Float32" => EditorNumericInput.Wrap(input, d => Float(input, .1f, d), unit, commit),
            "Float64" => EditorNumericInput.Wrap(input, d => Double(input, .1, d), unit, commit),
            _ => input
        };
    }
}
