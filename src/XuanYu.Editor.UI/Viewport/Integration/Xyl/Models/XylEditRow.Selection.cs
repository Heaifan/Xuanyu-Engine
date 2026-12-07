using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace XuanYu.Editor.UI;

internal sealed partial class XylEditRow
{
    private IEnumerable<(TemplatedControl Control, string Field)> SelectionFields()
    {
        yield return (_name, "name");
        yield return (_value, _output ? "expression" : "defaultValue");
        yield return (_type, _output ? "type" : "defaultValue");
        if (!_output) yield return (_booleanValue, "defaultValue");
        if (_output) yield return (_formulaButton, "expression");
        yield return (_unitButton, "unit");
        yield return (_unit, "unit"); yield return (_description, "description");
    }
    public void BindSelection(Action<string> select)
    {
        foreach (var (control, field) in SelectionFields())
        {
            control.GotFocus += (_, _) => select(field);
        }
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            var visual = e.Source as Visual;
            var field = SelectionFields().FirstOrDefault(f => ReferenceEquals(visual, f.Control) ||
                (visual is not null && visual.GetVisualAncestors().Contains(f.Control))).Field;
            select(field ?? "name");
        }, RoutingStrategies.Tunnel, true);
    }
    public void PaintSelection(bool selected, string? field)
    {
        Background = selected ? EditorTheme.AccentSoft : null;
        BorderBrush = selected ? EditorTheme.Accent : EditorTheme.Border;
        foreach (var (control, key) in SelectionFields())
        {
            if (selected && field == key) control.BorderBrush = EditorTheme.Accent;
            else control.ClearValue(TemplatedControl.BorderBrushProperty);
        }
    }
}