using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private readonly HashSet<(bool Model, Guid Id)> _selectedNodes = [];

    private void WireNodeSelection(Border card, (bool Model, Guid Id) key)
    {
        card.AddHandler(PointerPressedEvent, (_, e) =>
        {
            var buttons = e.GetCurrentPoint(card).Properties;
            if (!buttons.IsLeftButtonPressed && !buttons.IsRightButtonPressed) return;
            _nodeCanvas.Focus(); _nodeCanvas.SelectConnection(-1);
            if (buttons.IsLeftButtonPressed && (e.KeyModifiers & KeyModifiers.Control) != 0)
            {
                if (!_selectedNodes.Add(key)) _selectedNodes.Remove(key);
                e.Handled = true;
            }
            else if (!_selectedNodes.Contains(key)) { _selectedNodes.Clear(); _selectedNodes.Add(key); }
            PaintNodeSelection(); ShowNodeSelection();
        }, RoutingStrategies.Tunnel);
    }

    private void PaintNodeSelection()
    {
        foreach (var (key, card) in _nodeCards)
        {
            bool selected = _selectedNodes.Contains(key);
            var colors = key.Model ? XylExperimentPalette.Model : XylExperimentPalette.Object;
            card.Background = selected ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
            card.BorderBrush = selected ? EditorTheme.Accent : colors.Accent;
        }
    }

    private void MoveSelectedNodes((bool Model, Guid Id) key, Point position)
    {
        var delta = position - _nodePositions[key];
        _nodePositions[key] = position;
        if (_selectedNodes.Contains(key))
            foreach (var other in _selectedNodes)
            {
                if (other == key) continue;
                Point next = _nodePositions[other] + delta;
                _nodePositions[other] = next; _nodeCanvas.MoveItem(_nodeCards[other], next);
            }
        RefreshNodeLinks();
    }

    private void SelectAllNodes()
    {
        _nodeCanvas.SelectConnection(-1); _selectedNodes.UnionWith(_nodeCards.Keys);
        PaintNodeSelection(); ShowNodeSelection();
    }

    private void ShowNodeSelection() => _status($"实验网格 · 已选中 {_selectedNodes.Count} 个节点 · Ctrl 多选 · Del 移出");

    private void DeleteSelectedNodes()
    {
        if (_selectedNodes.Count == 0) return;
        var objects = _selectedNodes.Where(k => !k.Model).Select(k => k.Id).ToArray();
        var models = _selectedNodes.Where(k => k.Model).Select(k => k.Id).ToArray();
        Edit(() => _session.RemoveMaterials(objects, models));
        _status($"已移出 {objects.Length + models.Length} 个实验节点，原始资产不变。");
    }

    private bool HandleNodeSelectionKeys(KeyEventArgs e)
    {
        if (e.Key == Key.A && e.KeyModifiers == KeyModifiers.Control) SelectAllNodes();
        else if (e.Key == Key.C && e.KeyModifiers == KeyModifiers.Control) Run(CopySelectedNodes);
        else if (e.Key == Key.V && e.KeyModifiers == KeyModifiers.Control) Run(PasteNodes);
        else if (e.Key == Key.D && e.KeyModifiers == KeyModifiers.Shift) Run(DuplicateSelectedNodes);
        else if (e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.None &&
            _nodeCanvas.SelectedConnection < 0 && _selectedNodes.Count > 0) Run(DeleteSelectedNodes);
        else if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None)
        { _selectedNodes.Clear(); _nodeCanvas.SelectConnection(-1); PaintNodeSelection(); ShowNodeSelection(); }
        else return false;
        e.Handled = true; return true;
    }
}