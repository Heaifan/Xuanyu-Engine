using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia.Controls;
using Avalonia.Input;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void WireNodeCommands()
    {
        _nodeCanvas.ConnectionHint = "单击选择 · Del 断开 · 右键菜单";
        _nodeCanvas.ConnectionPressed += SelectNodeWire;
        _nodeCanvas.ConnectionDeleteRequested += () => Run(DeleteSelectedNodeWire);
        _nodeCanvas.KeyDown += (_, e) =>
        {
            if (ShortcutBlocked(e)) return;
            if (e.Key == Key.Escape && _nodeWirePointer is not null)
            { CancelNodeWire(); e.Handled = true; return; }
            if (HandleNodeSelectionKeys(e)) return;
            if (!MatchesShortcut("edit.undo", e) && !IsRedoShortcut(e)) return;
            e.Handled = true;
            Run(() => Edit(() => _session.History(IsRedoShortcut(e))));
        };
    }

    private void SelectNodeWire(int index, bool context)
    {
        _selectedNodes.Clear(); PaintNodeSelection();
        _nodeCanvas.SelectConnection(index);
        if (index < 0) { if (context) OpenNodeBackgroundMenu(); return; }
        var wire = _nodeWires[index];
        var source = _session.State.Objects.Single(o => o.Object.Id == wire.Source.ObjectId).Object;
        var property = source.Properties.Single(p => p.Id == wire.Source.PropertyId);
        var model = _session.State.Models.Single(m => m.InstanceId == wire.Target.ModelId);
        var parameter = model.Model.Parameters.Single(p => p.Name == wire.Target.Parameter);
        _status($"连线：{source.Name}/{property.Name} → {model.Name}/{parameter.Name} · {wire.Pairs.Count} 个组合 · Del 断开");
        if (!context) return;
        var menu = new ContextMenu();
        void Add(string label, Action command)
        {
            var item = new MenuItem { Header = label };
            item.Click += (_, _) => Run(command); menu.Items.Add(item);
        }
        Add("定位来源 · " + source.Name, () => _nodeCanvas.Reveal(_nodeCards[(false, wire.Source.ObjectId)]));
        Add("定位目标 · " + model.Name, () => _nodeCanvas.Reveal(_nodeCards[(true, wire.Target.ModelId)]));
        Add("编辑输入设置…", () =>
        { _inputObjects[model.InstanceId] = wire.Pairs[0].ObjectId; EditNodeInput(model, parameter); });
        Add($"断开连接（{wire.Pairs.Count} 个组合） · Del", () => DisconnectNodeWire(wire));
        _nodeCanvas.ContextMenu = menu;
        menu.Closed += (_, _) => { if (_nodeCanvas.ContextMenu == menu) _nodeCanvas.ContextMenu = null; };
        menu.Open(_nodeCanvas);
    }

    private void DeleteSelectedNodeWire()
    {
        int index = _nodeCanvas.SelectedConnection;
        if (index >= 0) DisconnectNodeWire(_nodeWires[index]);
    }

    private void DisconnectNodeWire(NodeWire wire) => Edit(() => _session.DisconnectObjectBinding(
        wire.Source.ObjectId, wire.Source.PropertyId, wire.Target.ModelId, wire.Target.Parameter));
}