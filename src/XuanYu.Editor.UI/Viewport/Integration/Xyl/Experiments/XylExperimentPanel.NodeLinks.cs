using Avalonia;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private sealed record NodeSource(Guid ObjectId, Guid PropertyId, int Row, bool Boolean);
    private sealed record NodeTarget(Guid ModelId, string Parameter, int Row, bool Boolean);
    private sealed record NodeWire(NodeSource Source, NodeTarget Target, List<XylExperimentPair> Pairs);
    private readonly List<NodeWire> _nodeWires = [];

    private void RefreshNodeLinks()
    {
        _nodeWires.Clear(); var state = _session.State;
        foreach (var model in state.Models)
            foreach (var item in state.Objects)
            {
                var pair = new XylExperimentPair(item.Object.Id, model.InstanceId);
                var inputs = _session.EffectiveInputsFor(pair);
                foreach (var (parameter, row) in model.Model.Parameters.Select((p, i) => (p, i)))
                {
                    if (inputs.GetValueOrDefault(parameter.Name) is not XylExperimentInput.Bound bound) continue;
                    var sourceObject = state.Objects.Single(o => o.Object.Id == bound.ObjectId).Object;
                    var (property, index) = sourceObject.Properties.Select((p, i) => (Property: p, Index: i)).Single(p => p.Property.Id == bound.PropertyId);
                    var source = new NodeSource(bound.ObjectId, bound.PropertyId, index, property.Value.IsBoolean);
                    var target = new NodeTarget(model.InstanceId, parameter.Name, row, parameter.DefaultValue.IsBoolean);
                    var wire = _nodeWires.FirstOrDefault(w => w.Source == source && w.Target == target);
                    if (wire is null) _nodeWires.Add(new(source, target, [pair])); else wire.Pairs.Add(pair);
                }
            }
        PaintNodeLinks();
    }

    private void PaintNodeLinks(Point? preview = null)
    {
        var links = _nodeWires.Select(w => (SourcePoint(w.Source), TargetPoint(w.Target))).ToList();
        if (preview is Point point && _nodeWireStart is { } start) links.Add((SourcePoint(start), point));
        _nodeCanvas.SetConnections(links, preview is not null);
    }

    private Point SourcePoint(NodeSource source) => NodePort(EditorCanvas2D.AreaOf(_nodeCards[(false, source.ObjectId)]), source.Row, false);
    private Point TargetPoint(NodeTarget target) => NodePort(EditorCanvas2D.AreaOf(_nodeCards[(true, target.ModelId)]), target.Row, true);

    // 公共寻路器按距卡片边缘 5 DIP 的端口中心定位所属节点。
    private static Point NodePort(Rect card, int row, bool input) => new(
        input ? card.Left + 5 : card.Right - 5,
        card.Top + 1 + NodeHeaderHeight + (row + .5) * NodeRowHeight);
}