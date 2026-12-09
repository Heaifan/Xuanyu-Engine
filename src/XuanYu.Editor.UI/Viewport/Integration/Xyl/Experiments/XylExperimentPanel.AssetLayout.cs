using Avalonia;
using Avalonia.Controls;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private XylExperimentLayout CaptureExperimentLayout(bool captureRatio = true)
    {
        if (captureRatio && IsVisible && TopLevel.GetTopLevel(this) is not null) CaptureMaterialRatio();
        var valid = _session.State.Objects.Select(o => (false, o.Object.Id))
            .Concat(_session.State.Models.Select(m => (true, m.InstanceId))).ToHashSet();
        var positions = _nodePositions.Where(p => valid.Contains(p.Key))
            .OrderBy(p => p.Key.Model).ThenBy(p => p.Key.Id)
            .Select(p => new XylExperimentNodePosition(p.Key.Model, p.Key.Id, p.Value.X, p.Value.Y)).ToArray();
        return new(_showNodes, (int)_workspaceMode, _tableRatio, _graphRatio, positions);
    }

    private void ApplyExperimentLayout(XylExperimentLayout layout)
    {
        foreach (var position in layout.Positions)
            _nodePositions.Add((position.Model, position.Id), new Point(position.X, position.Y));
        SwitchNodes(layout.Nodes);
        _tableRatio = layout.TableRatio; _graphRatio = layout.GraphRatio;
        _workspaceMode = (WorkspaceMode)layout.Mode; ApplyMaterialLayout();
    }
}
