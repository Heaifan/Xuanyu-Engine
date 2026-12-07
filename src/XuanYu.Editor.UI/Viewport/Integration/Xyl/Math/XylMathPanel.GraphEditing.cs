using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private void RequireGraphSource()
    {
        if (!SourceReady || HasPendingNames) throw new InvalidOperationException("请先完成当前 JSON 或表格编辑。");
    }
    private void DeleteGraphNode(XylMathGraphNode node)
    {
        RequireGraphSource();
        var dependents = _graph.Links.Where(l => KeyOf(l.From) == KeyOf(node) && l.To.Kind != XylMathNodeKind.Output)
            .Select(l => l.To.Name).Distinct(StringComparer.Ordinal).ToArray();
        void Commit()
        {
            if (!_session.ApplyDefinition(XylMathWiring.RemoveNode(_session.Definition, node))) return;
            SetGraphSelection(null, false); Refresh(true); _graphCanvas.Focus();
            if (dependents.Length > 0) ShowResultError("未解析变量 " + node.Name + " · " + string.Join(", ", dependents));
            _status("已删除节点：" + node.Name);
        }
        if (dependents.Length == 0) { Commit(); return; }
        _dialog("删除节点 · " + node.Name, new TextBlock { Width = 380, TextWrapping = TextWrapping.Wrap,
            Text = "以下公式仍依赖此变量：" + string.Join(", ", dependents) +
                "\n确认删除后保留这些公式为未解析草稿，不会自动删除或修改其他节点。" }, Commit);
    }
    private void DisconnectGraphWire(GraphWire wire) => DisconnectGraphPort(wire.Target, wire.Port, wire.Source);
    private void DisconnectGraphPort(XylMathGraphNode target, int index, string? source = null)
    {
        RequireGraphSource();
        var port = _wirePorts[target][index];
        if (port.Dependencies.Count == 0) return;
        IReadOnlyList<string> dependencies = source is null ? port.Dependencies : [source];
        void Commit(string? replacement)
        {
            var model = XylMathWiring.Disconnect(_session.Definition, target, port, ResolveWireModel(target), dependencies, replacement);
            if (!_session.ApplyDefinition(model)) return;
            SetGraphSelection(null, false); Refresh(true); _graphCanvas.Focus();
            _status("已断开：" + target.Name + " · " + port.Label);
        }
        if (target.Kind != XylMathNodeKind.Output && port.Argument < 0)
        {
            EditFormula(GraphRow(target), "断开依赖 · " + string.Join(", ", dependencies), Commit); return;
        }
        // 一个嵌套实参可能对应多条可见依赖线，恢复默认值会断开整个实参。
        if (port.Argument >= 0 && port.Dependencies.Count > 1)
            _dialog("断开模型实参", new TextBlock { Width = 360, TextWrapping = TextWrapping.Wrap,
                Text = "此参数包含多个依赖：" + string.Join(", ", port.Dependencies) +
                    "\n确认后整个实参恢复源模型默认值。" }, () => Commit(null));
        else Commit(null);
    }
}