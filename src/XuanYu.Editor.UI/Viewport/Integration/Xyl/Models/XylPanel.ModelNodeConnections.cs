using Avalonia.Controls;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private const string FormulaLinkHint = "公式依赖（只读）· 修改公式以断开连接";
    private readonly List<(string Source, string Target)> _nodeLinkItems = [];

    private void WireNodeConnectionSelection()
    {
        _nodeCanvas.ConnectionHint = FormulaLinkHint;
        _nodeCanvas.ConnectionPressed += SelectNodeConnection;
        _nodeCanvas.ConnectionDeleteRequested += () =>
        { UpdateNodeStatus(); Status(FormulaLinkHint); };
    }
    private void SelectNodeConnection(int index, bool context)
    {
        if (index < 0)
        {
            _modelSelection = null; PaintModelSelection(); return;
        }
        var (source, target) = _nodeLinkItems[index];
        SelectModelItem(new XylModelSourceSelection("outputs", target, "expression"));
        _nodeCanvas.SelectConnection(index); UpdateNodeStatus();
        if (context) OpenNodeConnectionMenu(source, target);
    }
    private void OpenNodeConnectionMenu(string source, string target)
    {
        var output = new XylModelSourceSelection("outputs", target, "expression");
        var input = new XylModelSourceSelection("parameters", source, "name");
        var menu = new ContextMenu();
        AddConnectionCommand(menu, "编辑公式…", () => EditNodeFormula(output));
        AddConnectionCommand(menu, "定位源节点 · " + source, () => LocateConnectionNode(input));
        AddConnectionCommand(menu, "定位目标节点 · " + target, () => LocateConnectionNode(output));
        _nodeCanvas.ContextMenu = menu;
        menu.Closed += (_, _) => _nodeCanvas.ContextMenu = null;
        menu.Open(_nodeCanvas);
    }
    private static void AddConnectionCommand(ContextMenu menu, string title, Action action)
    {
        var item = new MenuItem { Header = title };
        item.Click += (_, _) => action(); menu.Items.Add(item);
    }
    private void LocateConnectionNode(XylModelSourceSelection key)
    {
        SelectModelItem(key);
        if (SelectedPreviewNode() is { } node) _nodeCanvas.Reveal(node);
    }
    private string NodeSelectionText()
    {
        if (_nodeCanvas.SelectedConnection >= 0)
        {
            var (source, target) = _nodeLinkItems[_nodeCanvas.SelectedConnection];
            return $"{source} → {target}  |  {FormulaLinkHint}";
        }
        if (SelectedPreviewNode() is { } node && _modelSelection is { } key)
        {
            var area = EditorCanvas2D.AreaOf(node);
            string category = key.Collection == "parameters" ? "输入" : "输出";
            return $"选中：{key.Name}（{category}）  X:{area.X:0.#}  Y:{area.Y:0.#}";
        }
        return "滚轮缩放 · 中键平移 · Home 适应视图";
    }
}