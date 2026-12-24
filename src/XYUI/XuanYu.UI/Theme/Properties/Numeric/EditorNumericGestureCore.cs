using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace XuanYu.Editor.UI;

public enum EditorNumericGesturePhase
{
    Pressed,
    Moved,
    Finished
}

public readonly record struct EditorNumericGestureEvent(
    EditorNumericGesturePhase Phase,
    double DeltaSteps,
    double TotalSteps,
    double Multiplier,
    bool WasDragging);

public static class EditorNumericGestureCore
{
    public static void Attach(Control target, Action<EditorNumericGestureEvent> update)
    {
        double startX = 0, previousSteps = 0;
        bool pressed = false, dragging = false;

        target.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (!e.GetCurrentPoint(target).Properties.IsLeftButtonPressed) return;
            startX = e.GetPosition(target).X;
            previousSteps = 0;
            pressed = true;
            dragging = false;
            e.Pointer.Capture(target);
            update(new(EditorNumericGesturePhase.Pressed, 0, 0, 1, false));
            e.Handled = true;
        }, RoutingStrategies.Tunnel);

        target.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            if (!pressed) return;
            double pixels = e.GetPosition(target).X - startX;
            if (!dragging && Math.Abs(pixels) < 4) return;
            dragging = true;
            double totalSteps = Math.Truncate(pixels / 5);
            double deltaSteps = totalSteps - previousSteps;
            previousSteps = totalSteps;
            if (deltaSteps != 0)
                update(new(EditorNumericGesturePhase.Moved, deltaSteps, totalSteps,
                    Multiplier(e.KeyModifiers), true));
            e.Handled = true;
        }, RoutingStrategies.Tunnel);

        target.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (!pressed) return;
            Finish();
            if (e.Pointer.Captured == target) e.Pointer.Capture(null);
            e.Handled = true;
        }, RoutingStrategies.Tunnel);

        target.PointerCaptureLost += (_, _) => Finish();

        void Finish()
        {
            if (!pressed) return;
            pressed = false;
            update(new(EditorNumericGesturePhase.Finished, 0, previousSteps, 1, dragging));
            dragging = false;
        }
    }

    public static double Multiplier(KeyModifiers modifiers) =>
        (modifiers & KeyModifiers.Shift) != 0 ? .1 :
        (modifiers & KeyModifiers.Control) != 0 ? 10 : 1;
}
