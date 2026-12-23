using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace XuanYu.Editor.UI;

internal static class EditorNumericGesture
{
    internal static void Attach(TextBox input, Action<double> adjust, Action? commit)
    {
        double start = 0, previous = 0;
        bool pressed = false, dragging = false;
        input.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (!e.GetCurrentPoint(input).Properties.IsLeftButtonPressed) return;
            start = e.GetPosition(input).X;
            previous = 0; pressed = true; dragging = false;
            input.Focus(); input.SelectAll();
            e.Pointer.Capture(input); e.Handled = true;
        }, RoutingStrategies.Tunnel);
        input.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            if (!pressed) return;
            double pixels = e.GetPosition(input).X - start;
            if (!dragging && Math.Abs(pixels) < 4) return;
            dragging = true;
            double steps = Math.Truncate(pixels / 5);
            double delta = steps - previous;
            previous = steps;
            if (delta != 0) adjust(delta * Multiplier(e.KeyModifiers));
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        input.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (!pressed) return;
            Finish();
            e.Pointer.Capture(null); e.Handled = true;
        }, RoutingStrategies.Tunnel);
        input.PointerCaptureLost += (_, _) => Finish();
        input.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key is not (Key.Up or Key.Down)) return;
            adjust((e.Key == Key.Up ? 1 : -1) * Multiplier(e.KeyModifiers));
            commit?.Invoke(); e.Handled = true;
        }, RoutingStrategies.Tunnel);
        void Finish()
        {
            if (!pressed) return;
            pressed = false;
            if (dragging) commit?.Invoke();
            dragging = false;
        }
    }

    private static double Multiplier(KeyModifiers modifiers) =>
        (modifiers & KeyModifiers.Shift) != 0 ? .1 :
        (modifiers & KeyModifiers.Control) != 0 ? 10 : 1;
}
