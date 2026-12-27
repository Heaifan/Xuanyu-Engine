using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private const double NodeWidth = 220, NodeHeaderHeight = 32, NodeRowHeight = 24, NodeGap = 24;
    private readonly Dictionary<(bool Model, Guid Id), Border> _nodeCards = [];

    private void RefreshNodes()
    {
        CancelNodeWire(); _nodeCards.Clear(); _nodeTargets.Clear();
        var items = new List<(Control, Rect)>();
        double objectY = 30, modelY = 30;
        foreach (var item in _session.State.Objects)
            objectY += AddNode(items, (false, item.Object.Id), item.Object.Name,
                ObjectNodeRows(item.Object), new Point(30, objectY)) + NodeGap;
        foreach (var item in _session.State.Models)
            modelY += AddNode(items, (true, item.InstanceId), item.Name,
                ModelNodeRows(item), new Point(340, modelY)) + NodeGap;
        _selectedNodes.IntersectWith(_nodeCards.Keys);
        _nodeCanvas.SetItems(items); RefreshNodeLinks(); PaintNodeSelection();
    }

    private double AddNode(List<(Control, Rect)> items, (bool Model, Guid Id) key,
        string name, StackPanel rows, Point fallback)
    {
        var colors = key.Model ? XylExperimentPalette.Model : XylExperimentPalette.Object;
        var title = NodeText(name); title.FontSize = 13; title.FontWeight = FontWeight.SemiBold; title.Foreground = colors.Accent;
        var header = new Border { Height = NodeHeaderHeight, Child = title, Background = colors.Header, Padding = new Thickness(EditorSpacing.Md, 0) };
        ToolTip.SetTip(header, name + " · 右键操作");
        var card = new Border { Background = EditorTheme.PanelBg, BorderBrush = colors.Accent, BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius, Child = new StackPanel { Children = { header, rows } }, ClipToBounds = true };
        // 公式包含分式及多行，节点高度由实际内容测量；端口行仍保持固定高度。
        rows.Measure(new Size(NodeWidth - 2, double.PositiveInfinity));
        double height = NodeHeaderHeight + rows.DesiredSize.Height + 2;
        if (!_nodePositions.TryGetValue(key, out var position)) _nodePositions[key] = position = fallback;
        card.ContextMenu = NodeMenu(key, name);
        WireNodeSelection(card, key);
        WireNodeEdit(title, () => { if (key.Model) EditModelCopy(_session.State.Models.Single(m => m.InstanceId == key.Id));
            else EditObjectCopy(_session.State.Objects.Single(o => o.Object.Id == key.Id)); });
        _nodeCards.Add(key, card); items.Add((card, new Rect(position, new Size(NodeWidth, height))));
        _nodeCanvas.WireItemDrag(header, card, () => _nodeSnap, p => MoveSelectedNodes(key, p));
        header.PointerReleased += (_, _) => AutoSaveExperiment();
        return height;
    }

    private ContextMenu NodeMenu((bool Model, Guid Id) key, string name)
    {
        Guid asset = key.Model ? _session.State.Models.Single(m => m.InstanceId == key.Id).AssetId : _session.State.Objects.Single(o => o.Object.Id == key.Id).AssetId;
        var menu = new ContextMenu();
        void Add(string label, Action action)
        {
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => Run(action); menu.Items.Add(item);
        }
        if (key.Model) Add("编辑实验模型…", () => EditModelCopy(_session.State.Models.Single(m => m.InstanceId == key.Id)));
        else Add("编辑实验对象…", () => EditObjectCopy(_session.State.Objects.Single(o => o.Object.Id == key.Id)));
        Add("定位原始资产", () => _commands?.LocateToolResource(AssetPath(asset)));
        Add("打开原始资产", () => { if (key.Model) _openModel(AssetPath(asset)); else _openObject(AssetPath(asset)); });
        Add("重命名实验材料", () => RenameNodeMaterial(key, name));
        Add("复制选中节点 · Ctrl+C", CopySelectedNodes);
        Add("粘贴节点 · Ctrl+V", PasteNodes);
        Add("快速复制 · Shift+D", DuplicateSelectedNodes);
        Add("移出当前节点", () => Edit(() => { if (key.Model) _session.RemoveModel(key.Id); else _session.RemoveObject(key.Id); }));
        Add("移出选中节点 · Del", DeleteSelectedNodes);
        return menu;
    }

    private void WireNodeEdit(Control control, Action edit)
    {
        control.PointerPressed += (_, e) =>
        {
            if (e.ClickCount != 2 || !e.GetCurrentPoint(control).Properties.IsLeftButtonPressed) return;
            e.Handled = true; Run(edit);
        };
    }
}