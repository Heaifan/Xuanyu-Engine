using Avalonia.Input;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void WireDrop()
    {
        DragDrop.SetAllowDrop(this, true);
        DragDrop.AddDragOverHandler(this, (_, e) =>
        { e.DragEffects = _commands?.MathModelDragPath(e.DataTransfer) is not null || _commands?.ExperimentObjectDragPath(e.DataTransfer) is not null ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; });
        DragDrop.AddDropHandler(this, (_, e) =>
        {
            e.Handled = true; e.DragEffects = DragDropEffects.None;
            Run(() => { if (_localModelEditor is not null) return; if (_commands?.MathModelDragPath(e.DataTransfer) is { } m) AddMaterial(m, true);
                else if (_commands?.ExperimentObjectDragPath(e.DataTransfer) is { } o) AddMaterial(o, false); else return;
                e.DragEffects = DragDropEffects.Copy; });
        });
    }
}