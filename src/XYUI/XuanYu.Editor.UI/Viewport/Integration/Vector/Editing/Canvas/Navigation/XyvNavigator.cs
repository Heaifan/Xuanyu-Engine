using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed class XyvNavigator : Control
{
    private readonly XyvCanvas _canvas;
    private IPointer? _pointer;
    public XyvNavigator(XyvCanvas canvas)
    {
        _canvas = canvas; ClipToBounds = true;
        canvas.ViewChanged += InvalidateVisual;
        canvas.NavigatorChanged += InvalidateVisual;
        PointerCaptureLost += (_, _) => _pointer = null;
        ToolTip.SetTip(this, "单击或拖动定位视口，蓝框表示当前可见范围。");
    }
    public override void Render(DrawingContext context)
    { base.Render(context); _canvas.DrawNavigator(context, Bounds.Size); }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || _canvas.IsWorkspaceGestureActive) return;
        _pointer = e.Pointer; e.Pointer.Capture(this);
        _canvas.NavigateTo(e.GetPosition(this), Bounds.Size); e.Handled = true;
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_pointer != e.Pointer) return;
        _canvas.NavigateTo(e.GetPosition(this), Bounds.Size); e.Handled = true;
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pointer != e.Pointer || e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _pointer = null; e.Pointer.Capture(null); e.Handled = true;
    }
}