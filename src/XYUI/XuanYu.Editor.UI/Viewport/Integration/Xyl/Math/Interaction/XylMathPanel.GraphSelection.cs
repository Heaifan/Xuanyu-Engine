using Avalonia.Controls;
using Avalonia.Threading;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private void FocusGraphNode(XylMathGraphNode node)
    {
        _graphCanvas.Focus(); SetGraphSelection(KeyOf(node), false);
        if (!SourceReady || _sourceIndex is null) return;
        if (node.Kind == XylMathNodeKind.Output)
        {
            _selectedRow = null; _selectedField = null; PaintRows(); UpdateMathInspector();
            int index = _session.Definition.Outputs.ToList().IndexOf(node.Name);
            if (_sourceIndex.Find("outputs", index.ToString(System.Globalization.CultureInfo.InvariantCulture)) is { } range) Reveal(range);
            return;
        }
        var row = GraphRow(node);
        SelectRow(row, node.Kind == XylMathNodeKind.Input ? "inputs" : "formulas", node.Kind == XylMathNodeKind.Input ? "defaultValue" : "expression");
    }
    private void SelectGraphSymbol(string name, bool input)
    {
        var node = _graph.Nodes.FirstOrDefault(n => n.Name == name && n.Kind != XylMathNodeKind.Output &&
            (n.Kind == XylMathNodeKind.Input) == input);
        SetGraphSelection(node is null ? null : KeyOf(node), false);
    }
    private void SelectGraphPath(string[] path, string? scalar)
    {
        XylMathGraphNode? node = path[0] switch
        {
            "inputs" => _graph.Nodes.FirstOrDefault(n => n.Kind == XylMathNodeKind.Input && n.Name == path[1]),
            "formulas" => _graph.Nodes.FirstOrDefault(n => (n.Kind is XylMathNodeKind.Formula or XylMathNodeKind.Reference) && n.Name == path[1]),
            "outputs" => _graph.Nodes.FirstOrDefault(n => n.Kind == XylMathNodeKind.Output && n.Name == scalar),
            "references" => ResolveReferenceSelection(path[1]),
            _ => null
        };
        SetGraphSelection(node is null ? null : KeyOf(node), true);
    }
    private XylMathGraphNode? ResolveReferenceSelection(string alias)
    {
        var matches = _graph.Nodes.Where(n => n.Aliases.Contains(alias)).ToArray();
        return matches.FirstOrDefault(n => KeyOf(n) == _graphSelection) ?? (matches.Length == 1 ? matches[0] : null);
    }
    private void RestoreGraphTableSelection(string? field)
    {
        var node = _graph.Nodes.FirstOrDefault(n => KeyOf(n) == _graphSelection);
        _selectedRow = node is null || node.Kind == XylMathNodeKind.Output ? null : GraphRow(node);
        _selectedField = _selectedRow is null ? null : field ?? (node!.Kind == XylMathNodeKind.Input ? "defaultValue" : "expression");
        PaintRows(); UpdateMathInspector();
    }
    private void SetGraphSelection((XylMathNodeKind, string)? key, bool reveal)
    {
        _graphCanvas.SelectConnection(-1); _graphSelection = key; PaintGraphSelection();
        if (!reveal || !_showGraph) return;
        var card = _cards.FirstOrDefault(p => KeyOf(p.Key) == key).Value;
        if (card is not null) Dispatcher.UIThread.Post(() => _graphCanvas.Reveal(card), DispatcherPriority.Loaded);
    }
    private void PaintGraphSelection()
    {
        foreach (var (node, card) in _cards)
        {
            bool selected = KeyOf(node) == _graphSelection;
            card.Background = EditorTheme.PanelBg;
            card.BorderBrush = selected ? EditorTheme.Accent : XylMathNodePalette.Border(node.Kind);
        }
    }
    private void AddGraphOutput()
    {
        RequireSource(); var model = _session.Definition;
        var names = model.Inputs.Select(p => p.Name).Concat(model.Formulas.Select(f => f.Name)).Where(n => !model.Outputs.Contains(n)).ToArray();
        if (names.Length == 0) throw new InvalidOperationException("没有尚未公开的变量。");
        var choice = EditorPropertyChoices.Choice(names, 0, 240);
        _dialog("选择公开输出", choice, () => ToggleGraphOutput(names[choice.SelectedIndex], true));
    }
    private void ToggleGraphOutput(string name, bool enabled)
    {
        RequireSource(); var model = _session.Definition;
        var outputs = model.Outputs.Where(n => n != name).ToList(); if (enabled) outputs.Add(name);
        _session.ApplyDefinition(model with { Outputs = outputs }); Refresh(true);
    }
}