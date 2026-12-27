using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyl;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private readonly EditorCanvas2D _nodeCanvas = new();
    private readonly List<(XylModelSourceSelection Key, Border Node)> _previewNodes = [];
    private readonly Dictionary<(string Collection, string Name), Point> _nodePositions = new();
    private XylEditDocument? _layoutDocument;
    private readonly TextBlock _previewTitle = new() { FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _nodeZoom = new() { Text = "100%", VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _nodeStatus = new() { FontSize = 11, Foreground = EditorTheme.TextSub, TextWrapping = TextWrapping.Wrap };
    private readonly Dictionary<string, string[]> _nodeDependencies = new(StringComparer.Ordinal);
    private bool _snapNodes;
    private Control BuildNodePreview()
    {
        WireNodeConnectionSelection();
        var navigator = new EditorCanvasNavigator(_nodeCanvas);
        var map = BuildNavigator(navigator);
        var bar = BuildNodeTools(map);
        var plot = new Grid { ClipToBounds = true, Children = { _nodeCanvas, map } };
        var info = new Border { Background = EditorTheme.PanelHeaderBg, Padding = new Thickness(EditorSpacing.Md, EditorSpacing.Xs),
            Child = _nodeStatus, BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0, 1, 0, 0) };
        var body = new Grid { RowDefinitions = new("Auto,*,Auto") };
        Place(body, bar, 0, 0); Place(body, plot, 1, 0); Place(body, info, 2, 0);
        _nodeCanvas.ViewChanged += () => _nodeZoom.Text = $"{_nodeCanvas.ZoomPercent:0.#}%";
        return EditorContainerLayout.Section("模型编辑 · 节点", body);
    }
    private void RefreshNodePreview()
    {
        bool newDocument = !ReferenceEquals(_layoutDocument, _document);
        if (newDocument) { _layoutDocument = _document; _nodePositions.Clear(); }
        var model = _document.Model.Definition;
        _previewTitle.Text = model.Name; _previewNodes.Clear(); _nodeDependencies.Clear();
        var items = new List<(Control Item, Rect Area)>();
        int i = 0;
        foreach (var p in model.Parameters)
        {
            var key = new XylModelSourceSelection("parameters", p.Name, "name");
            items.Add((BuildInputNode(key, p), NodeArea(key, new Point(40, 40 + i++ * 124), 190, 98)));
        }
        int y = 40;
        foreach (var o in model.Outputs)
        {
            var key = new XylModelSourceSelection("outputs", o.Name, "name");
            var dependencies = XylExpressionDependencies.Read(o.Expression).ToArray();
            _nodeDependencies[o.Name] = dependencies;
            int height = 126 + dependencies.Length * 24;
            items.Add((BuildOutputNode(key, o, dependencies), NodeArea(key, new Point(340, y), 260, height)));
            y += height + 36;
        }
        var current = _previewNodes.Select(n => (n.Key.Collection, n.Key.Name)).ToHashSet();
        foreach (var key in _nodePositions.Keys.Where(k => !current.Contains(k)).ToArray()) _nodePositions.Remove(key);
        _nodeCanvas.SetItems(items);
        if (newDocument) _nodeCanvas.FitAll();
        RefreshNodeLinks(); PaintPreviewNodes();
    }
    private Rect NodeArea(XylModelSourceSelection key, Point fallback, double width, double height)
    {
        var id = (key.Collection, key.Name);
        if (!_nodePositions.TryGetValue(id, out var point)) _nodePositions[id] = point = fallback;
        return new Rect(point, new Size(width, height));
    }
    private void PaintPreviewNodes()
    {
        _nodeCanvas.SelectConnection(-1);
        foreach (var (key, node) in _previewNodes)
        {
            bool selected = key.SameItem(_modelSelection);
            node.Background = selected ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
            node.BorderBrush = selected ? EditorTheme.Accent : EditorTheme.Border;
        }
        UpdateNodeStatus();
    }
    private Control? SelectedPreviewNode() => _previewNodes.FirstOrDefault(n => n.Key.SameItem(_modelSelection)).Node;
    private void UpdateNodeStatus()
    {
        string selection = NodeSelectionText();
        _nodeStatus.Text = $"节点：{_previewNodes.Count}   连接：{_nodeCanvas.Connections.Count}   {selection}";
    }
}