using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private readonly EditorCanvas2D _graphCanvas = new() { SpreadConnections = true, BackgroundContextMenu = true, DotGrid = true };
    private readonly ContentControl _centerView = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch };
    private Control _tableView = null!, _graphView = null!;
    private Border _graphNavigator = null!;
    private Button _tableMode = null!, _graphMode = null!;
    private bool _showGraph, _snapGraph;
    private readonly Dictionary<(XylMathNodeKind Kind, string Name), Point> _positions = [];
    private readonly Dictionary<XylMathGraphNode, Border> _cards = [];
    private XylMathGraph _graph = new([], []);
    private (XylMathNodeKind Kind, string Name)? _graphSelection;
    private static (XylMathNodeKind, string) KeyOf(XylMathGraphNode n) => (n.Kind, n.Name);
    private Button GraphButton(string text, Action action) => EditorPropertyChoices.Button(text, text, () => Run(action));
    private Button GraphButton(string text, string geometry, Action action, bool toolbar = false)
    {
        return XylWorkspaceVisuals.Command(text, geometry, () => Run(action), toolbar, local: !toolbar);
    }
    private void SwitchGraph(bool nodes)
    {
        RequireSource(); _showGraph = nodes;
        _centerView.Content = nodes ? _graphView : _tableView;
        TopToolRow.Paint(_tableMode, !nodes); TopToolRow.Paint(_graphMode, nodes);
        if (nodes) { RefreshGraph(); _graphCanvas.FitAll(); }
        UpdatePosition();
    }
    private Control BuildGraph()
    {
        var navigator = _graphNavigator = new Border { Child = new EditorCanvasNavigator(_graphCanvas),
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(EditorSpacing.Md), BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1),
            Background = EditorTheme.PanelBg };
        var tools = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(EditorSpacing.Xs), VerticalAlignment = VerticalAlignment.Center };
        tools.Children.Add(GraphButton("添加输入", EditorIconPaths.AddInput, () => AddRow(false), toolbar: true));
        tools.Children.Add(GraphButton("添加公式", EditorIconPaths.Formula, () => AddRow(true), toolbar: true));
        tools.Children.Add(GraphButton("添加引用", EditorIconPaths.Reference, AddSelectedReference, toolbar: true));
        tools.Children.Add(GraphButton("添加输出", EditorIconPaths.AddOutput, AddGraphOutput, toolbar: true));
        tools.Children.Add(EditorContainerLayout.ToolbarDivider());
        tools.Children.Add(GraphButton("适应", EditorIconPaths.FitView, _graphCanvas.FitAll, toolbar: true));
        tools.Children.Add(XylWorkspaceVisuals.ModeButton("1:1", () => Run(_graphCanvas.ResetZoom)));
        tools.Children.Add(GraphButton("布局", EditorIconPaths.AutoLayout, ApplyAutoLayout, toolbar: true));
        tools.Children.Add(EditorContainerLayout.ToolbarDivider());
        AddGraphToggle(tools, "网格", _graphCanvas.ToggleGrid, () => _graphCanvas.GridVisible);
        AddGraphToggle(tools, "吸附", () => _snapGraph = !_snapGraph, () => _snapGraph);
        AddGraphToggle(tools, "导航", () => navigator.IsVisible = !navigator.IsVisible, () => navigator.IsVisible);
        var zoom = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(EditorSpacing.Sm, 0) };
        _graphCanvas.ViewChanged += () => zoom.Text = $"{_graphCanvas.ZoomPercent:0}%"; tools.Children.Add(zoom);
        foreach (var child in tools.Children)
            child.Margin = child is Border ? new Thickness(-0.5, 0, 3.5, EditorSpacing.Xs) : new Thickness(0, 0, EditorSpacing.Xs, EditorSpacing.Xs);
        WireReferenceDrop(); WireGraphCommands();
        var plot = new Grid { Children = { _graphCanvas, navigator }, ClipToBounds = true };
        var result = new Grid { RowDefinitions = new("Auto,*") }; Place(result, tools, 0, 0); Place(result, plot, 1, 0);
        return result;
    }
    private void AddGraphToggle(Panel tools, string text, Action action, Func<bool> state)
    {
        var button = XylWorkspaceVisuals.ModeButton(text, () => Run(action));
        button.Click += (_, _) => TopToolRow.Paint(button, state());
        TopToolRow.Paint(button, state()); tools.Children.Add(button);
    }
    private void ResetGraph() { _positions.Clear(); _graphSelection = null; _graphWires.Clear(); _graphCanvas.SelectConnection(-1); }
    private void RefreshGraph()
    {
        _graph = XylMathGraph.Build(_session.Definition);
        if (!_graph.Nodes.Any(n => KeyOf(n) == _graphSelection)) _graphSelection = null;
        if (!_showGraph) return;
        _cards.Clear(); _wirePorts.Clear(); _wireModels.Clear();
        var measured = new List<(XylMathGraphNode Node, Border Card, Size Size, int Column)>();
        var widths = new double[3];
        foreach (var node in _graph.Nodes)
        {
            int column = node.Kind == XylMathNodeKind.Input ? 0 : node.Kind == XylMathNodeKind.Output ? 2 : 1;
            _wirePorts[node] = XylMathWiring.Ports(node, ResolveWireModel(node));
            var card = BuildGraphCard(node); _cards.Add(node, card);
            var size = GraphCardSize(node, _wirePorts[node].Count);
            widths[column] = Math.Max(widths[column], size.Width); measured.Add((node, card, size, column));
        }
        var items = new List<(Control Item, Rect Area)>();
        var nextY = new[] { 30d, 30d, 30d };
        var x = new[] { 30d, 30 + widths[0] + 76, 30 + widths[0] + widths[1] + 152 };
        foreach (var (node, card, size, column) in measured)
        {
            var fallback = new Point(x[column], nextY[column]);
            if (!_positions.TryGetValue(KeyOf(node), out var point)) _positions[KeyOf(node)] = point = fallback;
            items.Add((card, new Rect(point, size))); nextY[column] += size.Height + 24;
        }
        _graphCanvas.SetItems(items); RefreshGraphLinks(); PaintGraphSelection();
    }
}