using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.UI.Left;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private void PaintRows()
    {
        int index = 0; foreach (var item in _rowViews)
        {
            bool selected = item.Id == _selected && item.Property == _property;
            bool alternate = item.Property is not null && index++ % 2 != 0;
            item.Row.Background = selected ? EditorTheme.AccentSoft : item.Property is null ? XylExperimentPalette.Object.Header :
                alternate ? XylExperimentPalette.Zebra : EditorTheme.PanelBg;
            item.Row.BorderBrush = selected || item.Property is null ? XylExperimentPalette.Object.Accent : XylExperimentPalette.GridLine;
            item.Row.BorderThickness = selected ? new Thickness(2, 0, 0, 0) : new Thickness(2, 0, 0, item.Property is null ? 1 : 0);
        }
    }
    private void Select(Guid id, Guid? property, string field = "id")
    {
        if (_rendering) return;
        if (_selected == id && _property == property) { LocateObjectSource(field); return; }
        if (!_sourceDraft) _commitDescription?.Invoke();
        _selected = id; _property = property;
        PaintRows(); Inspect(); LocateObjectSource(field); PersistWorkspace();
    }
}
