using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private sealed class VariableSelection
    {
        public string? Name { get; set; }
        public List<Action> Painters { get; } = new();
    }

    private void WireVariableCard(Button button, Border frame, string name, VariableSelection selection)
    {
        int clickCount = 0;
        IPointer? pointer = null;
        Point start = default;
        bool dragged = false;

        void Paint()
        {
            bool active = selection.Name == name || button.IsPointerOver || button.IsFocused;
            frame.Background = active ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
            frame.BorderBrush = active ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
            frame.BorderThickness = new Thickness(active ? 1.5 : 1);
        }

        button.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(button).Properties.IsLeftButtonPressed) return;
            button.Focus();
            selection.Name = name;
            clickCount = e.ClickCount;
            foreach (var paint in selection.Painters) paint();
            pointer = e.Pointer;
            start = e.GetPosition(button);
            dragged = false;
            pointer.Capture(button);
            Paint();
            e.Handled = true;
        };
        button.PointerMoved += (_, e) =>
        {
            if (pointer != e.Pointer) return;
            var delta = e.GetPosition(button) - start;
            if (!dragged && delta.X * delta.X + delta.Y * delta.Y >= 25) dragged = true;
            e.Handled = true;
        };
        button.PointerReleased += (_, e) =>
        {
            if (pointer != e.Pointer) return;
            bool wasDragged = dragged;
            bool doubleClick = clickCount >= 2;
            Point expressionPoint = e.GetPosition(_expression);
            pointer.Capture(null);
            pointer = null;
            dragged = false;
            if (wasDragged)
            {
                if (new Rect(_expression.Bounds.Size).Contains(expressionPoint))
                {
                    _expression.Focus();
                    Insert(name);
                }
            }
            else if (doubleClick)
            {
                Insert(name);
            }
            Paint();
            e.Handled = true;
        };
        button.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Insert(name);
                e.Handled = true;
            }
        };
        button.PointerCaptureLost += (_, _) =>
        {
            pointer = null;
            dragged = false;
            Paint();
        };
        button.PointerEntered += (_, _) => Paint();
        button.PointerExited += (_, _) => Paint();
        button.GotFocus += (_, _) => Paint();
        button.LostFocus += (_, _) => Paint();

        selection.Painters.Add(Paint);
    }
}
