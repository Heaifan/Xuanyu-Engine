using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private sealed record GraphWire(string Source, XylMathGraphNode Target, int Port);
    private readonly List<GraphWire> _graphWires = [];
    private void WireGraphCommands()
    {
        _graphCanvas.ConnectionHint = "单击选择 · Del 断开 · 右键菜单";
        _graphCanvas.ConnectionPressed += SelectGraphWire;
        _graphCanvas.ConnectionDeleteRequested += () => Run(DeleteSelectedGraphWire);
        _graphCanvas.KeyDown += (_, e) =>
        {
            if (ShortcutBlocked(e) || !MatchesShortcut("edit.delete", e) || IsGraphTextInput(e.Source)) return;
            if (_graphCanvas.SelectedConnection >= 0) { e.Handled = true; Run(DeleteSelectedGraphWire); }
            else if (_graph.Nodes.FirstOrDefault(n => KeyOf(n) == _graphSelection) is { } node)
            { e.Handled = true; Run(() => DeleteGraphNode(node)); }
        };
    }
    private static bool IsGraphTextInput(object? source) => source is Visual v &&
        (v is TextBox || v.GetVisualAncestors().Any(a => a is TextBox));
    private void WireGraphCardCommands(Border card, XylMathGraphNode node)
    {
        card.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(card).Properties.IsLeftButtonPressed || IsGraphTextInput(e.Source)) return;
            FocusGraphNode(node);
        };
        card.PointerReleased += (_, e) =>
        {
            if (e.Handled || e.InitialPressMouseButton != MouseButton.Right || IsGraphTextInput(e.Source)) return;
            e.Handled = true; FocusGraphNode(node); OpenGraphNodeMenu(card, node);
        };
    }
    private bool IsGraphBlank(Point screen) => new Rect(_graphCanvas.Bounds.Size).Contains(screen) &&
        (!_graphNavigator.IsVisible || !_graphNavigator.Bounds.Contains(screen)) &&
        !_graphCanvas.ItemAreas.Any(area => area.Contains(_graphCanvas.ToDocument(screen)));
    private void SelectGraphWire(int index, bool context)
    {
        _graphSelection = null; _selectedRow = null; PaintRows(); PaintGraphSelection();
        _graphCanvas.SelectConnection(index >= 0 && index < _graphWires.Count ? index : -1);
        if (_graphCanvas.SelectedConnection < 0) { if (context) OpenGraphBackgroundMenu(); return; }
        var wire = _graphWires[index];
        _status($"连线：{wire.Source} → {wire.Target.Name} · Del 断开");
        if (context) OpenGraphWireMenu(wire);
    }
    private void DeleteSelectedGraphWire()
    {
        int index = _graphCanvas.SelectedConnection;
        if (index >= 0 && index < _graphWires.Count) DisconnectGraphWire(_graphWires[index]);
    }
    private void LocateGraphNode(XylMathGraphNode node)
    {
        FocusGraphNode(node);
        if (_cards.TryGetValue(node, out var card)) _graphCanvas.Reveal(card);
    }
}