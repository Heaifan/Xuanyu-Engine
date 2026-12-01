using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private IPointer? _boxPointer;
    private Point _boxOrigin, _boxCurrent;
    private bool _boxAdd;
    private int[] _objectSelection = [];
    public event Action<int[]>? ObjectsSelected;
    public event Action? ObjectSelectionStarted;
    public void SetObjectSelection(int primary, IReadOnlyList<int> indices)
    { _objectSelection = indices.ToArray(); SetSelection(primary); }
    private int PickCanvasObject(Point p) => _editingEnabled
        ? PickPreviewLayer(_interactionDocument, DocumentAt(p))
        : _drawing?.PickLayer(DocumentAt(p), _focusOutside == 0 ? _focusLayers : []) ?? -1;
    private bool BeginBoxSelection(Point p, PointerPressedEventArgs e)
    {
        if (_editingEnabled && _tool != XyvTool.Select) return false;
        bool ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        if (_editingEnabled && !ctrl && (HitHandle(p) != XyvHandle.None || !shift && PickCanvasObject(p) >= 0)) return false;
        ObjectSelectionStarted?.Invoke();
        _boxOrigin = _boxCurrent = p; _boxAdd = ctrl;
        _boxPointer = e.Pointer; e.Pointer.Capture(this); InvalidateVisual(); return true;
    }
    private bool MoveBoxSelection(Point p, IPointer pointer)
    {
        if (_boxPointer != pointer) return false;
        _boxCurrent = new(Math.Clamp(p.X, Plot.Left, Plot.Right), Math.Clamp(p.Y, Plot.Top, Plot.Bottom));
        InvalidateVisual(); return true;
    }
    private bool FinishBoxSelection(Point p, IPointer pointer)
    {
        if (!MoveBoxSelection(p, pointer)) return false;
        var end = _boxCurrent;
        bool drag = Math.Abs(end.X - _boxOrigin.X) >= 3 || Math.Abs(end.Y - _boxOrigin.Y) >= 3;
        int[] hits = _interactionDocument is not { } doc ? [] : drag
            ? XyvBoxSelection.Pick(doc, _drawing, DocumentAt(_boxOrigin), DocumentAt(end), _focusOutside == 0 ? _focusLayers : [])
            : new[] { PickCanvasObject(end) }.Where(i => i >= 0).ToArray();
        if (_boxAdd)
        {
            var selected = _objectSelection.ToHashSet();
            foreach (int hit in hits) if (drag || !selected.Remove(hit)) selected.Add(hit);
            hits = selected.Order().ToArray();
        }
        CancelBoxSelection(); ObjectsSelected?.Invoke(hits); return true;
    }
    private void CancelBoxSelection()
    {
        var pointer = _boxPointer; _boxPointer = null;
        if (pointer is not null && pointer.Captured == this) pointer.Capture(null);
        InvalidateVisual();
    }
    private void DrawObjectSelection(DrawingContext context)
    {
        if (_editingEnabled && _objectSelection.Length <= 1) return;
        if ((_gestureDrawing ?? _drawing) is not { } scene) return;
        foreach (int index in _objectSelection)
            if (scene.LayerBounds(index) is { } b)
                context.DrawRectangle(null, SelectionPen, new Rect(Project(b.Left, b.Top), Project(b.Right, b.Bottom)));
    }
    private void DrawBoxSelection(DrawingContext context)
    {
        if (_boxPointer is null) return;
        var a = _boxOrigin; var b = _boxCurrent;
        var bounds = new Rect(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X-a.X), Math.Abs(b.Y-a.Y));
        context.DrawRectangle(new SolidColorBrush(Color.FromArgb(30, 55, 125, 210)), SelectionPen, bounds);
    }
}