using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorCanvas2D
{
    internal void WireItemDrag(Control header, Control card, Func<bool> snap, Action<Point> moved, Action? selected = null)
    {
        IPointer? pointer = null; Vector offset = default;
        header.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(header).Properties.IsLeftButtonPressed ||
                e.Source is Visual visual && (visual is TextBox || visual.GetVisualAncestors().Any(a => a is TextBox))) return;
            selected?.Invoke(); offset = ToDocument(e.GetPosition(this)) - AreaOf(card).TopLeft;
            pointer = e.Pointer; pointer.Capture(header); e.Handled = true;
        };
        header.PointerMoved += (_, e) =>
        {
            if (pointer != e.Pointer) return;
            var p = ToDocument(e.GetPosition(this)) - offset;
            if (snap())
            {
                double step = DotGrid ? DotGridStep : 20;
                p = new Point(Math.Round(p.X / step) * step, Math.Round(p.Y / step) * step);
            }
            MoveItem(card, p); moved(p); e.Handled = true;
        };
        header.PointerReleased += (_, e) =>
        { if (pointer == e.Pointer) { pointer = null; e.Pointer.Capture(null); e.Handled = true; } };
        header.PointerCaptureLost += (_, _) => pointer = null;
    }
}