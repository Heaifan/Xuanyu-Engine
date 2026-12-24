using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace XuanYu.Editor.UI;

internal static class EditorNumericGesture
{
    internal static void Attach(TextBox input, Action<double> adjust, Action? commit)
    {
        bool dragging = false;
        EditorNumericGestureCore.Attach(input, gesture =>
        {
            if (gesture.Phase == EditorNumericGesturePhase.Pressed)
            {
                dragging = false;
                input.Focus();
                input.SelectAll();
            }
            else if (gesture.Phase == EditorNumericGesturePhase.Moved)
            {
                dragging = true;
                adjust(gesture.DeltaSteps * gesture.Multiplier);
            }
            else if (gesture.Phase == EditorNumericGesturePhase.Finished)
            {
                if (dragging) commit?.Invoke();
                dragging = false;
            }
        });
        input.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key is not (Key.Up or Key.Down)) return;
            double direction = e.Key == Key.Up ? 1 : -1;
            adjust(direction * EditorNumericGestureCore.Multiplier(e.KeyModifiers));
            commit?.Invoke();
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
    }
}
