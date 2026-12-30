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
        void Paint()
        {
            bool active = selection.Name == name;
            frame.Background = active || button.IsPointerOver ? EditorTheme.AccentSoft : EditorTheme.PanelBg;
            frame.BorderBrush = active ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
            frame.BorderThickness = new Thickness(active ? 1.5 : 1);
        }

        WireVariableCardPointer(button, name, Paint, () => Insert(name), () =>
        {
            selection.Name = name;
            foreach (var painter in selection.Painters) painter();
        });
        button.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            Insert(name);
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        button.PointerEntered += (_, _) => Paint();
        button.PointerExited += (_, _) => Paint();
        button.GotFocus += (_, _) => Paint();
        button.LostFocus += (_, _) => Paint();
        selection.Painters.Add(Paint);
    }
}
