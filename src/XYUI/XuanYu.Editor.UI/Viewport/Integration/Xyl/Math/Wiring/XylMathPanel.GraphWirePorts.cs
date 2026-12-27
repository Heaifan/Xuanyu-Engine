using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private readonly Dictionary<XylMathGraphNode, IReadOnlyList<XylMathWirePort>> _wirePorts = [];
    private readonly Dictionary<Guid, IXylExecutableModel?> _wireModels = [];
    private IXylExecutableModel? ResolveWireModel(XylMathGraphNode node)
    {
        if (node.Kind != XylMathNodeKind.Reference || _resources is null ||
            !XylExpressionWiring.TryReadCall(node.Text, out string alias, out _) ||
            !_session.Definition.References.ContainsKey(alias)) return null;
        return ResolveReference(alias);
    }
    private IXylExecutableModel? ResolveReference(string alias)
    {
        if (_resources is null || !_session.Definition.References.TryGetValue(alias, out Guid id)) return null;
        if (_wireModels.TryGetValue(id, out var cached)) return cached;
        try { return _wireModels[id] = _resources.LoadXylModel(id); }
        catch (Exception error) when (error is XylModelException or InvalidOperationException or IOException or FormatException or System.Text.Json.JsonException)
        { _status("引用端口读取失败：" + error.Message); return _wireModels[id] = null; }
    }
    private string ReferenceDisplayName(string alias) => ResolveReference(alias) switch
    {
        XylCompiledMathModel model => model.Definition.Name,
        XylCompiledModel model => model.Definition.Name,
        XylCompiledCompositeModel model => model.Definition.Name,
        _ => alias
    };
    private void AddWireSockets(Grid layout, XylMathGraphNode node)
    {
        if (node.Kind != XylMathNodeKind.Output) layout.Children.Add(WireSocket(node, -1, OutputSocketY(node)));
        var ports = _wirePorts[node];
        for (int i = 0; i < ports.Count; i++)
        {
            double y = InputSocketY(node, i);
            if (node.Kind == XylMathNodeKind.Output) { layout.Children.Add(WireSocket(node, i, y)); continue; }
            var port = ports[i];
            var row = new Grid { ColumnDefinitions = new("*,Auto"), Height = GraphPortHeight, ColumnSpacing = EditorSpacing.Sm,
                VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(15, y - GraphPortHeight / 2, 12, 0), IsHitTestVisible = false };
            Place(row, GraphText(port.Label, EditorTheme.TextMain), 0, 0);
            if (node.Kind == XylMathNodeKind.Formula && port.Dependencies.Count == 1)
            {
                string name = port.Dependencies[0];
                string value = _graphValues.TryGetValue(name, out var computed) ? computed :
                    _graph.Nodes.FirstOrDefault(n => n.Kind == XylMathNodeKind.Input && n.Name == name)?.Text ?? "—";
                var label = GraphText(value, EditorTheme.TextSub); label.MaxWidth = 84; label.TextAlignment = TextAlignment.Right;
                Place(row, label, 0, 1);
            }
            layout.Children.Add(row); layout.Children.Add(WireSocket(node, i, y));
        }
    }
    private Control WireSocket(XylMathGraphNode node, int port, double y)
    {
        var socket = new Border { Width = 14, Height = 18, Background = Brushes.Transparent,
            HorizontalAlignment = port < 0 ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, y - 9, 0, 0),
            Child = new Avalonia.Controls.Shapes.Ellipse { Width = 8, Height = 8, Fill = port < 0 ? XylMathNodePalette.For(node.Kind).Accent : EditorTheme.PanelBg,
                Stroke = XylMathNodePalette.For(node.Kind).Accent, StrokeThickness = 1.5,
                HorizontalAlignment = port < 0 ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false } };
        ToolTip.SetTip(socket, port < 0 ? "拖动输出：" + node.Name : "连接输入：" + _wirePorts[node][port].Label);
        WireSocketDrag(socket, node, port); return socket;
    }
    private Point WirePoint(XylMathGraphNode node, int port)
    {
        var r = EditorCanvas2D.AreaOf(_cards[node]);
        return port < 0 ? new Point(r.Right - 5, r.Top + 1 + OutputSocketY(node)) : new Point(r.Left + 5, r.Top + 1 + InputSocketY(node, port));
    }
    private void RefreshGraphLinks(Point? pointer = null)
    {
        var links = new List<(Point From, Point To)>();
        _graphWires.Clear();
        var symbols = _graph.Nodes.Where(n => n.Kind != XylMathNodeKind.Output).ToDictionary(n => n.Name, StringComparer.Ordinal);
        foreach (var (node, ports) in _wirePorts)
            for (int i = 0; i < ports.Count; i++)
                foreach (string name in ports[i].Dependencies)
                    if (symbols.TryGetValue(name, out var from))
                    {
                        _graphWires.Add(new(name, node, i));
                        links.Add((WirePoint(from, -1), WirePoint(node, i)));
                    }
        bool preview = pointer is Point && _wireStart is { } startNode && _cards.ContainsKey(startNode.Node);
        if (preview && pointer is Point p && _wireStart is { } start)
            links.Add(start.Port < 0 ? (WirePoint(start.Node, -1), p) : (p, WirePoint(start.Node, start.Port)));
        _graphCanvas.SetConnections(links, preview);
    }
}