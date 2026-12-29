using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private sealed class VariableSelection
    {
        public string? Name { get; set; }
        public List<Action> Painters { get; } = new();
    }

    private void InsertAt(string value, int offset)
    {
        _expression.Document.Replace(offset, 0, value);
        _expression.Focus();
        _expression.CaretOffset = offset + value.Length;
        _expression.TextArea.Caret.Show();
    }

    private void WireVariableCard(Button button, Border frame, string name, VariableSelection selection)
    {
        int clickCount = 0;
        IPointer? pointer = null;
        Point start = default;
        bool dragged = false;
        var textView = _expression.TextArea.TextView;

        int? GetExpressionOffset(PointerEventArgs e)
        {
            Point point = e.GetPosition(textView);
            if (!new Rect(textView.Bounds.Size).Contains(point) ||
                textView.GetPosition(point) is not { } position)
                return null;

            var line = _expression.Document.GetLineByNumber(position.Line);
            return Math.Clamp(line.Offset + position.Column - 1, line.Offset, line.EndOffset);
        }

        void Paint()
        {
            bool active = selection.Name == name;
            frame.Background = active || button.IsPointerOver ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
            frame.BorderBrush = active ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
            frame.BorderThickness = new Thickness(active ? 1.5 : 1);
        }

        button.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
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
        }, RoutingStrategies.Tunnel);
        button.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            if (pointer != e.Pointer) return;
            var delta = e.GetPosition(button) - start;
            if (!dragged && delta.X * delta.X + delta.Y * delta.Y >= 25)
            {
                dragged = true;
                _expression.Focus();
            }

            if (dragged)
            {
                if (GetExpressionOffset(e) is int offset)
                {
                    _expression.CaretOffset = offset;
                    _expression.TextArea.Caret.Show();
                }
                else
                {
                    _expression.TextArea.Caret.Hide();
                }
            }

            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        button.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (pointer != e.Pointer) return;
            bool wasDragged = dragged;
            bool doubleClick = clickCount >= 2;
            int? dropOffset = wasDragged ? GetExpressionOffset(e) : null;
            pointer.Capture(null);
            pointer = null;
            dragged = false;
            if (dropOffset is int offset)
            {
                InsertAt(name, offset);
            }
            else if (doubleClick)
            {
                Insert(name);
            }
            Paint();
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        button.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Insert(name);
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
        button.PointerCaptureLost += (_, _) =>
        {
            pointer = null;
            dragged = false;
            _expression.TextArea.Caret.Hide();
            Paint();
        };
        button.PointerEntered += (_, _) => Paint();
        button.PointerExited += (_, _) => Paint();
        button.GotFocus += (_, _) => Paint();
        button.LostFocus += (_, _) => Paint();

        selection.Painters.Add(Paint);
    }
}
