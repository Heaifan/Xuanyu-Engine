using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Xyv;
namespace XuanYu.Editor.UI;
internal sealed partial class XyvCanvas
{
    private XyvDocument? _interactionDocument, _gestureSource, _gesturePreview;
    private XyvNativeScene? _gestureDrawing;
    private XyvTool _tool = XyvTool.Select, _gestureTool;
    private int _selected = -1, _gestureIndex;
    private XyvHandle _gestureHandle;
    private bool _editingEnabled = true, _modal;
    private IPointer? _editPointer;
    private Point _gestureStart, _mouse;
    private bool _hasMouse;
    public Func<XyvDocument?>? GetEditSource { get; set; }
    public event Action<int>? SelectionChanged;
    public event Action<XyvDocument, int>? EditCommitted;
    public event Action<XyvTool>? ToolChanged;
    public event Action<string>? EditError;
    public void SetInteractionDocument(XyvDocument document)
    { CancelGesture(); if(!ReferenceEquals(_interactionDocument,document)) _activeHandle=null; _interactionDocument = document; }
    public void SetSelection(int index) { if(_selected!=index) _activeHandle=null; _selected = index; InvalidateVisual(); }
    public void SetEditingEnabled(bool enabled) { CancelGesture(); _editingEnabled = enabled; InvalidateVisual(); }
    public void SetTool(XyvTool tool) { CancelGesture(); _tool = tool; _activeHandle=null; ToolChanged?.Invoke(tool); InvalidateVisual(); }
    private XyvPoint DocumentAt(Point p) => _camera.ToDocument(new(p.X - Ruler, p.Y - 24));
    private bool StartGesture(XyvTool tool, Point p, IPointer? pointer, bool modal = false, XyvHandle handle = XyvHandle.None)
    {
        var source = GetEditSource?.Invoke();
        int index = _selected;
        if (!XyvObjectGesture.IsDrawing(tool) && handle == XyvHandle.None && (!modal && tool == XyvTool.Select || index < 0))
        {
            var doc=source??_interactionDocument;
            int hit=PickPreviewLayer(doc, DocumentAt(p));
            if (doc is null || hit<0 || !_objectSelection.Any(i=>IsWithin(doc,hit,i)))
            { index=hit; SetSelection(index); SelectionChanged?.Invoke(index); }
        }
        if (source is null) return false;
        _gestureIndices = XyvObjectGesture.IsDrawing(tool) ? [] : _objectSelection.Length>1 ? _objectSelection.ToArray() : [index];
        if (!XyvObjectGesture.IsDrawing(tool) && (index<0 || CurrentGestureFrame(source,_gestureIndices,index) is null)) return false;
        if (_gestureIndices.Any(source.IsLayerEditLocked))
        { EditError?.Invoke("图层或其子层已锁定，请先解锁。"); return false; }
        _gestureSource = source; _gestureTool = tool; _gestureIndex = index;
        _gestureStart = p; _editPointer = pointer; _modal = modal; _gestureHandle = handle;
        BeginObjectSnap(source,tool,index);
        pointer?.Capture(this); return true;
    }
    private void UpdateGesture(Point p, KeyModifiers modifiers)
    {
        if (_gestureSource is not { } source) return;
        double dx = p.X - _gestureStart.X;
        double dy = p.Y - _gestureStart.Y;
        _snapHit = null;
        if (!_modal && dx * dx + dy * dy < 9)
        { _gesturePreview = null; _gestureDrawing = null; InvalidateVisual(); return; }
        try
        {
            bool shift = modifiers.HasFlag(KeyModifiers.Shift);
            var start = DocumentAt(_gestureStart);
            var end = GestureEnd(p,start,shift);
            if (XyvObjectGesture.IsDrawing(_gestureTool))
            { var hit = _snapHit; start=Snap(start); _snapHit=hit; }
            var preview = _gestureIndices.Length>1 ? XyvObjectGesture.Preview(source,_gestureTool,_gestureIndices,start,end,shift)
                : _gestureTool == XyvTool.Scale && _gestureHandle != XyvHandle.None
                ? XyvResizeGesture.Preview(source, _gestureIndex, _gestureHandle, start, end, shift, modifiers.HasFlag(KeyModifiers.Alt))
                : XyvObjectGesture.Preview(source, _gestureTool, _gestureIndex, start, end, shift);
            _gestureDrawing = preview.Visual as XyvNativeScene;
            _gesturePreview = preview;
            InvalidateVisual();
        }
        catch (Exception error) { _gesturePreview = null; _gestureDrawing = null; _snapHit=null; InvalidateVisual(); EditError?.Invoke(error.Message); }
    }
    private void FinishGesture(Point p, KeyModifiers modifiers)
    {
        UpdateGesture(p, modifiers);
        var preview = _gesturePreview;
        int index = XyvObjectGesture.IsDrawing(_gestureTool) ? (preview?.Layers.Count ?? 0) - 1 : _gestureIndex;
        CancelGesture();
        if (preview is { CanUndo: true })
        {
            EditCommitted?.Invoke(preview, index);
            SetTool(XyvTool.Select);
        }
    }
    private void CancelGesture()
    {
        CancelBoxSelection();
        CancelPathInteraction();
        var pointer = _editPointer;
        _editPointer = null; _gestureSource = null; _gesturePreview = null; _gestureDrawing = null; _modal = false;
        _snapHit=null; _snapTargets=[]; _movingVertices=[];
        if (pointer is not null && pointer.Captured == this) pointer.Capture(null);
        InvalidateVisual();
    }
}