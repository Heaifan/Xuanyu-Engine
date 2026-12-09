using Avalonia.Controls;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private void WireGraphDrag(Control header, Border card, XylMathGraphNode node) =>
        _graphCanvas.WireItemDrag(header, card, () => _snapGraph,
            p => { _positions[KeyOf(node)] = p; RefreshGraphLinks(); }, () => FocusGraphNode(node));
}