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
    }

    private void WireVariableCard(Button button, Border frame, string name, VariableSelection selection)
    {
        int clickCount = 0;
        IPointer? pointer = null;
        Point start = default;
        bool dragged = false;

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
            if (!dragged && delta.X * delta.X + delta.Y * delta.Y >= 25) dragged = true;
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        button.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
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
                var textView = _expression.TextArea.TextView;
                Point dropPoint = e.GetPosition(textView);
                if (new Rect(textView.Bounds.Size).Contains(dropPoint) &&
                    textView.GetPosition(dropPoint) is { } textPosition)
                {
                    var line = _expression.Document.GetLineByNumber(textPosition.Line);
                    int offset = Math.Clamp(line.Offset + textPosition.Column - 1, line.Offset, line.EndOffset);
                    InsertAt(name, offset);
                }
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
            Paint();
        };
        button.PointerEntered += (_, _) => Paint();
        button.PointerExited += (_, _) => Paint();
        button.GotFocus += (_, _) => Paint();
        button.LostFocus += (_, _) => Paint();

        selection.Painters.Add(Paint);
    }
}
