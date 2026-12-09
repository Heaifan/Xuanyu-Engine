using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private readonly Dictionary<NodeTarget, Border> _nodeTargets = [];
    private NodeSource? _nodeWireStart;
    private IPointer? _nodeWirePointer;
    private NodeTarget? _nodeWireHover;

    private void WireNodeSocket(Border socket, NodeSource source)
    {
        socket.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(socket).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            if (_running is not null) { _status("请先结束或取消实验。"); return; }
            _nodeCanvas.Focus(); _nodeWireStart = source; _nodeWirePointer = e.Pointer;
            e.Pointer.Capture(socket); PaintNodeLinks(_nodeCanvas.ToDocument(e.GetPosition(_nodeCanvas)));
        };
        socket.PointerMoved += (_, e) =>
        {
            if (_nodeWirePointer != e.Pointer) return;
            var screen = e.GetPosition(_nodeCanvas);
            var target = HitNodeTarget(screen); MarkNodeTarget(target);
            PaintNodeLinks(target is null ? _nodeCanvas.ToDocument(screen) : TargetPoint(target)); e.Handled = true;
        };
        socket.PointerReleased += (_, e) =>
        {
            if (_nodeWirePointer != e.Pointer || e.GetCurrentPoint(socket).Properties.IsLeftButtonPressed) return;
            var target = HitNodeTarget(e.GetPosition(_nodeCanvas)); e.Handled = true;
            CancelNodeWire();
            if (target is not null) Run(() => Edit(() => _session.ConnectObjectBinding(source.ObjectId, source.PropertyId, target.ModelId, target.Parameter)));
            else _status("未连接：请拖至兼容的模型输入端口。");
        };
        socket.PointerCaptureLost += (_, _) => { if (_nodeWirePointer is not null) CancelNodeWire(); };
    }

    private NodeTarget? HitNodeTarget(Point screen)
    {
        if (_nodeWireStart is not { } source || !new Rect(_nodeCanvas.Bounds.Size).Contains(screen)) return null;
        NodeTarget? closest = null; double distance = 16 * 16;
        foreach (var target in _nodeTargets.Keys)
        {
            if (target.Boolean != source.Boolean) continue;
            var delta = _nodeCanvas.ToScreen(TargetPoint(target)) - screen;
            double squared = delta.X * delta.X + delta.Y * delta.Y;
            if (squared <= distance) { distance = squared; closest = target; }
        }
        return closest;
    }

    private void MarkNodeTarget(NodeTarget? target)
    {
        if (_nodeWireHover == target) return;
        if (_nodeWireHover is { } old) _nodeTargets[old].Background = Brushes.Transparent;
        _nodeWireHover = target;
        if (target is not null) _nodeTargets[target].Background = XylExperimentPalette.Model.Header;
    }

    private void CancelNodeWire()
    {
        if (_nodeWirePointer is not { } pointer) return;
        _nodeWireStart = null; _nodeWirePointer = null; MarkNodeTarget(null);
        pointer.Capture(null); PaintNodeLinks();
    }
}