using Avalonia.Controls;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private void OpenGraphMenu(Control owner, params (string Name, Action Command)[] commands)
    {
        var menu = new ContextMenu();
        foreach (var (name, command) in commands)
        {
            var item = new MenuItem { Header = name };
            item.Click += (_, _) => Run(command); menu.Items.Add(item);
        }
        owner.ContextMenu = menu;
        menu.Closed += (_, _) => { if (owner.ContextMenu == menu) owner.ContextMenu = null; };
        menu.Open(owner);
    }
    private void OpenGraphNodeMenu(Border card, XylMathGraphNode node)
    {
        if (node.Kind == XylMathNodeKind.Output)
            OpenGraphMenu(card, ("取消公开输出 · Del", () => DeleteGraphNode(node)));
        else OpenGraphMenu(card,
            (node.Kind == XylMathNodeKind.Input ? "编辑数值…" : "编辑公式…", () => EditGraphNode(node)),
            ("编辑单位…", () => EditUnit(GraphRow(node))), ("删除节点 · Del", () => DeleteGraphNode(node)));
    }
    private void OpenGraphWireMenu(GraphWire wire) => OpenGraphMenu(_graphCanvas,
        ("断开连接 · Del", () => DisconnectGraphWire(wire)),
        ("定位来源 · " + wire.Source, () => LocateGraphNode(_graph.Nodes.Single(n => n.Name == wire.Source && n.Kind != XylMathNodeKind.Output))),
        ("定位目标 · " + wire.Target.Name, () => LocateGraphNode(wire.Target)));
    private void OpenGraphBackgroundMenu() => OpenGraphMenu(_graphCanvas,
        ("添加输入", () => AddRow(false)), ("添加公式", () => AddRow(true)),
        ("添加所选模型引用", AddSelectedReference), ("添加公开输出", AddGraphOutput),
        ("自动排版", ApplyAutoLayout), ("适应视图", _graphCanvas.FitAll));
}