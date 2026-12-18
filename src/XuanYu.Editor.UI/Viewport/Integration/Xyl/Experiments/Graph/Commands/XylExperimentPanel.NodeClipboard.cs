using Avalonia;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private XylExperimentClipboard? _nodeClipboard;
    private readonly Dictionary<(bool Model, Guid Id), Point> _clipboardPositions = [];

    private void CopySelectedNodes()
    {
        if (_selectedNodes.Count == 0) { _status("请选择要复制的实验节点。"); return; }
        _nodeClipboard = _session.CopyMaterials(_selectedNodes.Where(k => !k.Model).Select(k => k.Id).ToArray(),
            _selectedNodes.Where(k => k.Model).Select(k => k.Id).ToArray());
        _clipboardPositions.Clear();
        foreach (var key in _selectedNodes) _clipboardPositions.Add(key, _nodePositions[key]);
        _status($"已复制 {_clipboardPositions.Count} 个实验节点 · Ctrl+V 粘贴");
    }

    private void PasteNodes()
    {
        if (_nodeClipboard is not { } clipboard) { _status("尚未复制实验节点。"); return; }
        double right = _nodeCards.Count == 0 ? 30 : _nodeCards.Values.Max(c => EditorCanvas2D.AreaOf(c).Right) + NodeGap;
        double left = _clipboardPositions.Values.Min(p => p.X);
        var offset = new Vector(right - left, 0);
        Edit(() =>
        {
            var pasted = _session.PasteMaterials(clipboard);
            _selectedNodes.Clear();
            foreach (var (oldId, newId) in pasted.Objects) PlacePastedNode(false, oldId, newId, offset);
            foreach (var (oldId, newId) in pasted.Models) PlacePastedNode(true, oldId, newId, offset);
        });
        if (_selectedNodes.Count > 0) _nodeCanvas.Reveal(_nodeCards[_selectedNodes.First()]);
        _status($"已粘贴 {_selectedNodes.Count} 个独立实验副本 · 原始资产不变");
    }

    private void PlacePastedNode(bool model, Guid source, Guid target, Vector offset)
    {
        var key = (model, target);
        _nodePositions.Add(key, _clipboardPositions[(model, source)] + offset);
        _selectedNodes.Add(key);
    }

    private void DuplicateSelectedNodes()
    {
        if (_selectedNodes.Count == 0) { _status("请选择要复制的实验节点。"); return; }
        CopySelectedNodes(); PasteNodes();
    }
}