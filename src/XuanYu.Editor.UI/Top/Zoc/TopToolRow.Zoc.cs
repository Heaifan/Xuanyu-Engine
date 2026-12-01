using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    private Button _worldZoc = null!, _simulationZoc = null!;
    private Button _zocFirst = null!, _zocSecond = null!, _zocClear = null!;

    private void BuildWorldZoc()
    {
        Divide(_world);
        _worldZoc = Add(_world, "控制域", _wb.ToggleZoc);
        _zocFirst = Add(_world, "A 槽", () => _wb.AssignSelectedZoc(false));
        _zocSecond = Add(_world, "B 槽", () => _wb.AssignSelectedZoc(true));
        _zocClear = Add(_world, "清除槽", _wb.ClearZocSlots);
        ToolTip.SetTip(_zocFirst, "选中组织后绑定 A 槽（蓝），再次点击解除该组织绑定");
        ToolTip.SetTip(_zocSecond, "选中组织后绑定 B 槽（红），再次点击解除该组织绑定");
        ToolTip.SetTip(_zocClear, "清除两个显示槽，不修改实体");
    }

    private void BuildSimulationZoc()
    {
        Divide(_simulation);
        _simulationZoc = Add(_simulation, "控制域", _wb.ToggleZoc);
    }

    private void RefreshZocButtons()
    {
        Paint(_worldZoc, _wb.Zoc.Enabled); Paint(_simulationZoc, _wb.Zoc.Enabled);
        Paint(_zocFirst, _wb.Zoc.FirstRoot is not null && _wb.Zoc.FirstRoot == _wb.Scene.SelectedId);
        Paint(_zocSecond, _wb.Zoc.SecondRoot is not null && _wb.Zoc.SecondRoot == _wb.Scene.SelectedId);
        _zocFirst.IsVisible = _zocSecond.IsVisible = _zocClear.IsVisible = !_wb.IsSimulating;
    }
}