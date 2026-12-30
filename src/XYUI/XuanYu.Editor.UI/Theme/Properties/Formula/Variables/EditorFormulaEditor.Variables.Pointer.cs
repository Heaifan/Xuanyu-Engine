using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private void WireVariableCardPointer(Button button, string name, Action paint, Action onDoubleClick, Action onSelect)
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

        button.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (!e.GetCurrentPoint(button).Properties.IsLeftButtonPressed) return;
            button.Focus();
            onSelect();
            pointer = e.Pointer;
            clickCount = e.ClickCount;
            start = e.GetPosition(button);
            dragged = false;
            pointer.Capture(button);
            paint();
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
            int? dropOffset = dragged ? GetExpressionOffset(e) : null;
            bool doubleClick = clickCount >= 2;
            pointer.Capture(null);
            pointer = null;
            dragged = false;
            if (dropOffset is int offset) InsertAt(name, offset);
            else if (doubleClick) onDoubleClick();
            paint();
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        button.PointerCaptureLost += (_, _) =>
        {
            pointer = null;
            dragged = false;
            _expression.TextArea.Caret.Hide();
            paint();
        };
    }
}
