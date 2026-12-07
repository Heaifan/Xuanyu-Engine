using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private sealed record WireEnd(XylMathGraphNode Node, int Port);
    private WireEnd? _wireStart;
    private IPointer? _wirePointer;
    private void WireSocketDrag(Control socket, XylMathGraphNode node, int port)
    {
        Point pressed = default;
        socket.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(socket).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            if (!SourceReady) { _status("请先完成当前 JSON 或表格编辑。"); return; }
            FocusGraphNode(node); _wireStart = new(node, port); _wirePointer = e.Pointer;
            pressed = e.GetPosition(_graphCanvas);
            e.Pointer.Capture(socket); RefreshGraphLinks(_graphCanvas.ToDocument(e.GetPosition(_graphCanvas)));
        };
        socket.PointerMoved += (_, e) =>
        {
            if (_wirePointer != e.Pointer) return;
            RefreshGraphLinks(_graphCanvas.ToDocument(e.GetPosition(_graphCanvas))); e.Handled = true;
        };
        socket.PointerReleased += (_, e) =>
        {
            if (_wirePointer != e.Pointer || e.GetCurrentPoint(socket).Properties.IsLeftButtonPressed) return;
            var start = _wireStart!; var screen = e.GetPosition(_graphCanvas);
            var end = HitWireEnd(screen, start.Port < 0);
            _wireStart = null; _wirePointer = null; e.Pointer.Capture(null); e.Handled = true;
            RefreshGraphLinks();
            if (end is not null) Run(() => CommitWire(start.Port < 0 ? start : end, start.Port < 0 ? end : start));
            else if (start.Port >= 0 && Math.Abs(screen.X - pressed.X) + Math.Abs(screen.Y - pressed.Y) >= 6 && IsGraphBlank(screen))
                Run(() => DisconnectGraphPort(start.Node, start.Port));
        };
        socket.PointerCaptureLost += (_, _) =>
        {
            if (_wirePointer is null) return;
            _wireStart = null; _wirePointer = null; RefreshGraphLinks();
        };
    }
    private WireEnd? HitWireEnd(Point screen, bool input)
    {
        WireEnd? closest = null; double distance = 16 * 16;
        foreach (var (node, ports) in _wirePorts)
        {
            if (!input && node.Kind == XylMathNodeKind.Output) continue;
            int first = input ? 0 : -1, last = input ? ports.Count : 0;
            for (int i = first; i < last; i++)
            {
                var delta = _graphCanvas.ToScreen(WirePoint(node, i)) - screen;
                double squared = delta.X * delta.X + delta.Y * delta.Y;
                if (squared <= distance) { distance = squared; closest = new(node, i); }
            }
        }
        return closest;
    }
    private void CommitWire(WireEnd source, WireEnd target)
    {
        RequireSource();
        var port = _wirePorts[target.Node][target.Port];
        var model = XylMathWiring.Connect(_session.Definition, source.Node.Name, target.Node, port, ResolveWireModel(target.Node));
        if (!_session.ApplyDefinition(model)) return;
        if (target.Node.Kind == XylMathNodeKind.Output) _graphSelection = (XylMathNodeKind.Output, source.Node.Name);
        else _graphSelection = KeyOf(target.Node);
        Refresh(true); _status("已连接：" + source.Node.Name + " → " + target.Node.Name);
    }
}