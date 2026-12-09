using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private readonly Dictionary<(bool Model, Guid Id), Border> _nodeCards = [];
    private void RefreshNodes()
    {
        _nodeCards.Clear(); var items = new List<(Control, Rect)>(); int index = 0;
        foreach (var item in _session.State.Objects)
            AddNode(items, (false, item.Object.Id), item.Object.Name, ObjectPropertyEditor(item.Object), 30, index++);
        index = 0;
        foreach (var item in _session.State.Models)
        {
            var body = new StackPanel { Spacing = 5 };
            body.Children.Add(ModelInputs(item));
            body.Children.Add(ButtonFor("编辑实验模型…", () => Run(() => EditModelCopy(item))));
            AddNode(items, (true, item.AssetId), item.Name, body, 620, index++);
        }
        var run = new StackPanel { Spacing = 5, Children = { Label("共享执行器 · 下方查看结果"), ButtonFor("运行实验", Start) } };
        AddNode(items, (true, Guid.Empty), "实验", run, 1210, 0);
        _nodeCanvas.SetItems(items); RefreshNodeLinks();
    }
    private void AddNode(List<(Control, Rect)> items, (bool Model, Guid Id) key, string name, Control body, double x, int index)
    {
        bool experiment = key.Id == Guid.Empty;
        var colors = experiment ? XylExperimentPalette.Experiment : key.Model ? XylExperimentPalette.Model : XylExperimentPalette.Object;
        var title = Label(name); title.Foreground = colors.Accent;
        var header = new Border { Child = title, Background = colors.Header, Padding = new Thickness(9, 5) };
        var layout = new Grid { RowDefinitions = new("30,*") }; Place(layout, header, 0, 0);
        Place(layout, ScrollBody(body, true), 1, 0);
        var card = new Border { Background = EditorTheme.PanelBg, BorderBrush = colors.Accent, BorderThickness = new Thickness(1),
            CornerRadius = EditorControlStyles.Radius, Child = layout, ClipToBounds = true };
        var size = new Size(experiment ? 220 : 520, experiment ? 110 : 240);
        if (!_nodePositions.TryGetValue(key, out var position)) _nodePositions[key] = position = new Point(x, 30 + index * 270);
        if (!experiment)
        {
            Guid asset = key.Model ? key.Id : _session.State.Objects.Single(o => o.Object.Id == key.Id).AssetId;
            var menu = new ContextMenu();
            void Add(string label, Action action)
            { var m = new MenuItem { Header = label }; m.Click += (_, _) => Run(action); menu.Items.Add(m); }
            Add("定位原始资产", () => _commands?.LocateToolResource(AssetPath(asset)));
            Add("打开原始资产", () => { if (key.Model) _openModel(AssetPath(asset)); else _openObject(AssetPath(asset)); });
            Add("重命名实验材料", () => RenameNodeMaterial(key, name));
            Add("移出实验", () => Edit(() => { if (key.Model) _session.RemoveModel(key.Id); else _session.RemoveObject(key.Id); }));
            card.ContextMenu = menu;
        }
        _nodeCards.Add(key, card); items.Add((card, new Rect(position, size)));
        _nodeCanvas.WireItemDrag(header, card, () => _nodeSnap, p => { _nodePositions[key] = p; RefreshNodeLinks(); });
    }
    private void RefreshNodeLinks()
    {
        var links = new List<(Point, Point)>(); var state = _session.State;
        foreach (var model in state.Models)
        {
            var target = EditorCanvas2D.AreaOf(_nodeCards[(true, model.AssetId)]);
            foreach (var item in state.Objects)
            {
                var sources = _session.EffectiveInputsFor(new(item.Object.Id, model.AssetId));
                foreach (var id in sources.Values.OfType<XylExperimentInput.Bound>().Select(b => b.ObjectId).Distinct())
                {
                    var source = EditorCanvas2D.AreaOf(_nodeCards[(false, id)]);
                    var link = (new Point(source.Right, source.Center.Y), new Point(target.Left, target.Center.Y));
                    if (!links.Contains(link)) links.Add(link);
                }
            }
            var sink = EditorCanvas2D.AreaOf(_nodeCards[(true, Guid.Empty)]);
            links.Add((new Point(target.Right, target.Center.Y), new Point(sink.Left, sink.Center.Y)));
        }
        _nodeCanvas.SetConnections(links);
    }
}