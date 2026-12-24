using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightNumberField
{
    private void WireInput()
    {
        EditorNumericGestureCore.Attach(_surface, OnNumericGesture);
        _edit.GotFocus += (_, _) => _edit.SelectAll();
        _edit.LostFocus += (_, _) => FinishEdit();
        _edit.KeyDown += OnKeyDown;
        _edit.TextChanged += (_, _) => ClearError();
    }

    private void BeginEdit()
    {
        _editing = true;
        _edit.Text = TransformNumber.Edit(_value);
        _surface.Child = SurfaceContent(_edit);
        FrameBorderBrush = EditorTheme.Accent;
        _edit.Focus();
        _edit.SelectAll();
    }

    private void FinishEdit()
    {
        if (!_editing) return;
        if (TransformNumber.TryParse(_edit.Text, out float parsed)) Apply(parsed);
        _editing = false;
        _surface.Child = SurfaceContent(_display);
        ClearError();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _edit.Text = TransformNumber.Edit(_value);
            FinishEdit();
        }
        else if (e.Key == Key.Enter)
        {
            if (TransformNumber.TryParse(_edit.Text, out _)) FinishEdit();
            else
            {
                FrameBorderBrush = Brushes.IndianRed;
                ToolTip.SetTip(_edit, "请输入有效数字，例如 -2.5");
            }
        }
        else if (e.Key is Key.Up or Key.Down)
        {
            float direction = e.Key == Key.Up ? 1f : -1f;
            direction *= (float)EditorNumericGestureCore.Multiplier(e.KeyModifiers);
            float start = TransformNumber.TryParse(_edit.Text, out float typed) ? typed : _value;
            Apply(TransformNumber.Step(start, _step, direction));
            _edit.SelectAll();
        }
        else return;
        e.Handled = true;
    }

    private void Apply(float next)
    {
        if (!float.IsFinite(next)) return;
        _display.Text = TransformNumber.Display(next);
        _edit.Text = TransformNumber.Edit(next);
        if (_value == next) return;
        _value = next;
        _changed(next);
    }

    private Avalonia.Media.IBrush FrameBorderBrush
    {
        set { if (_frame is not null) _frame.BorderBrush = value; else _surface.BorderBrush = value; }
    }

    private void ClearError()
    {
        FrameBorderBrush = _editing ? EditorTheme.Accent : EditorTheme.Border;
        ToolTip.SetTip(_edit, null);
    }
}
