using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyr;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private string? _dragToken, _dragInstruction;
    private Guid? _dragStep;
    private void WireDrag(Control control, string? instruction, Guid? step)
    {
        PointerPressedEventArgs? press = null; Point origin = default;
        control.PointerPressed += (_, e) =>
        { if (e.GetCurrentPoint(control).Properties.IsLeftButtonPressed) { press = e; origin = e.GetPosition(control); } };
        control.PointerReleased += (_, _) => press = null;
        control.PointerMoved += async (_, e) =>
        {
            if (press is not { } start || _dragToken is not null) return;
            if (!e.GetCurrentPoint(control).Properties.IsLeftButtonPressed) { press = null; return; }
            var delta = e.GetPosition(control) - origin;
            if (Math.Abs(delta.X) < 6 && Math.Abs(delta.Y) < 6) return;
            press = null; _dragInstruction = instruction; _dragStep = step; _dragToken = Guid.NewGuid().ToString("N");
            var data = new DataTransfer(); data.Add(DataTransferItem.CreateText(_dragToken));
            try { await DragDrop.DoDragDropAsync(start, data, step is null ? DragDropEffects.Copy : DragDropEffects.Move); }
            catch (Exception error) { Notice(error.Message); }
            finally { _dragToken = _dragInstruction = null; _dragStep = null; _blankDrop.Background = Brushes.Transparent; RefreshRows(); }
        };
    }
    private void WireBlankDrop(Control target)
    {
        DragDrop.SetAllowDrop(target, true);
        DragDrop.AddDragOverHandler(target, (_, e) =>
        {
            if (e.Handled) return;
            e.DragEffects = DropEffect(e); e.Handled = true;
            if (e.DragEffects != DragDropEffects.None) _blankDrop.Background = EditorTheme.AccentSoft;
        });
        DragDrop.AddDragLeaveHandler(target, (_, _) => _blankDrop.Background = Brushes.Transparent);
        DragDrop.AddDropHandler(target, (_, e) =>
        { _blankDrop.Background = Brushes.Transparent; ApplyDrop(e, XyrWorkflowSlot.Root(_draft.Steps.Count)); });
    }
    private void WireDrop(Border target, Func<double, XyrWorkflowSlot> resolve)
    {
        var guide = new Grid { Height = 6, IsVisible = false, IsHitTestVisible = false,
            Margin = new Thickness(-target.Padding.Left, -target.Padding.Top, -target.Padding.Right, -target.Padding.Bottom) };
        guide.Children.Add(new Border { Background = EditorTheme.Accent, Height = 2, VerticalAlignment = VerticalAlignment.Center });
        guide.Children.Add(new Avalonia.Controls.Shapes.Ellipse { Fill = EditorTheme.Accent, Width = 6, Height = 6,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center });
        var content = target.Child!; target.Child = null;
        target.Child = new Grid { Children = { content, guide } };
        DragDrop.SetAllowDrop(target, true);
        DragDrop.AddDragOverHandler(target, (_, e) =>
        {
            e.DragEffects = DropEffect(e); e.Handled = true;
            if (e.DragEffects == DragDropEffects.None) return;
            guide.VerticalAlignment = e.GetPosition(target).Y < target.Bounds.Height / 2
                ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            guide.IsVisible = true;
        });
        DragDrop.AddDragLeaveHandler(target, (_, _) => guide.IsVisible = false);
        DragDrop.AddDropHandler(target, (_, e) => { guide.IsVisible = false; ApplyDrop(e, resolve(e.GetPosition(target).Y)); });
    }
    private DragDropEffects DropEffect(DragEventArgs e) => _active.PendingSource is null && _dragToken is not null && e.DataTransfer.TryGetText() == _dragToken
        ? _dragStep is null ? DragDropEffects.Copy : DragDropEffects.Move : DragDropEffects.None;
    private void ApplyDrop(DragEventArgs e, XyrWorkflowSlot slot)
    {
        if (e.Handled) return;
        e.Handled = true; var effect = DropEffect(e); e.DragEffects = DragDropEffects.None;
        if (effect == DragDropEffects.None) return;
        try
        {
            if (_dragStep is Guid id)
            {
                _draft.Move(id, slot); _selected = id; _insertion = null; RefreshEditor(); Notice("已移动指令。");
            }
            else if (_dragInstruction is { } type) Insert(_registry.Get(type), slot);
            e.DragEffects = effect;
        }
        catch (Exception error) { Notice(error.Message); }
    }
}