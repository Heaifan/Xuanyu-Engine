using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private void WireGraphDrag(Control header, Border card, XylMathGraphNode node)
    {
        IPointer? pointer = null; Vector offset = default;
        header.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(header).Properties.IsLeftButtonPressed ||
                e.Source is Visual visual && (visual is TextBox || visual.GetVisualAncestors().Any(a => a is TextBox))) return;
            FocusGraphNode(node); offset = _graphCanvas.ToDocument(e.GetPosition(_graphCanvas)) - EditorCanvas2D.AreaOf(card).TopLeft;
            pointer = e.Pointer; pointer.Capture(header); e.Handled = true;
        };
        header.PointerMoved += (_, e) =>
        {
            if (pointer != e.Pointer) return;
            var p = _graphCanvas.ToDocument(e.GetPosition(_graphCanvas)) - offset;
            if (_snapGraph) p = new Point(Math.Round(p.X / 20) * 20, Math.Round(p.Y / 20) * 20);
            p = new Point(Math.Max(0, p.X), Math.Max(0, p.Y));
            _positions[KeyOf(node)] = p; _graphCanvas.MoveItem(card, p); RefreshGraphLinks(); e.Handled = true;
        };
        header.PointerReleased += (_, e) =>
        { if (pointer == e.Pointer) { pointer = null; e.Pointer.Capture(null); e.Handled = true; } };
        header.PointerCaptureLost += (_, _) => pointer = null;
    }
}