using Avalonia;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private ProjectContext? _layoutContext;

    internal void PersistGraphLayout(bool required = false)
    {
        if (_layoutContext is not { Current: not null } context || _session.AssetId is not Guid id || HasPendingEdits) return;
        var positions = _positions.Select(p => new XylMathNodePosition(p.Key.Kind, p.Key.Name, p.Value.X, p.Value.Y));
        var state = new XylMathLayoutState(_showGraph, XylMathLayoutStore.Match(_graph, positions));
        try { XylMathLayoutStore.Save(context, id, state); }
        catch (Exception error)
        {
            string message = "数学节点布局保存失败：" + error.Message;
            if (required) throw new InvalidOperationException(message, error);
            _status(message);
        }
    }

    private void RestoreGraphLayout(Guid id)
    {
        if (_layoutContext is not { } context || XylMathLayoutStore.Read(context, id) is not { } state) return;
        var graph = XylMathGraph.Build(_session.Definition);
        foreach (var p in XylMathLayoutStore.Match(graph, state.Nodes))
            _positions[(p.Kind, p.Name)] = new Point(p.X, p.Y);
        _showGraph = state.ShowGraph;
        _centerView.Content = _showGraph ? _graphView : _tableView;
        TopToolRow.Paint(_tableMode, !_showGraph); TopToolRow.Paint(_graphMode, _showGraph);
    }
}