using Avalonia;
using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private XyvPathHandle? _activeHandle;
    private Point _nodeStart;
    private IPointer? _pathPointer;
    private bool _releasePathCapture;
    private XyvDocument? _pathSource;
    private XyvDocument? _pathPreview;
    private readonly List<(XyvPoint Anchor,XyvPoint Out)> _penPoints=[];
    public bool SnapEnabled { get; set; }
    private bool SpecialPress(Point p,PointerPressedEventArgs e)
    {
        if(_tool is not (XyvTool.Nodes or XyvTool.Pen or XyvTool.Pivot)) return false;
        try
        {
            var source=GetEditSource?.Invoke(); if(source is null) return true;
            if(_tool==XyvTool.Pen) { BeginPointSnap(source); BeginPen(source,p,e.Pointer); return true; }
            if(_selected<0) { SelectionChanged?.Invoke(PickPreviewLayer(source, DocumentAt(p))); return true; }
            if(_tool==XyvTool.Pivot)
            {
                BeginPointSnap(source); var draft=source.CreateEditPreview(); draft.SetPivot(_selected,Snap(DocumentAt(p)));
                EditCommitted?.Invoke(draft,_selected); SetTool(XyvTool.Select); return true;
            }
            var handle=HitPathHandle(source,p);
            if(handle is null) { SelectionChanged?.Invoke(PickPreviewLayer(source, DocumentAt(p))); _activeHandle=null; return true; }
            _activeHandle=handle; _nodeStart=p; _pathSource=source; _pathPointer=e.Pointer;
            BeginPointSnap(source,_selected,handle.Value.Position); _pathPointer.Capture(this);
        }
        catch(Exception ex) { EditError?.Invoke(ex.Message); }
        return true;
    }
    private bool SpecialMove(Point p,IPointer pointer)
    {
        if(_pathPointer!=pointer)
        { if(_tool==XyvTool.Pen) { if(_penPoints.Count>0) Snap(DocumentAt(p)); InvalidateVisual(); } return false; }
        if(_tool==XyvTool.Pen)
        { var last=_penPoints[^1]; var point=DocumentAt(p); _penPoints[^1]=(last.Anchor,SnapEnabled?XyvSnap.Grid(point,_camera.MajorGridStep/5):point); _snapHit=null; InvalidateVisual(); return true; }
        try
        {
            if (Math.Abs(p.X-_nodeStart.X)+Math.Abs(p.Y-_nodeStart.Y)<3) { _pathPreview=null; _gestureDrawing=null; _snapHit=null; InvalidateVisual(); return true; }
            var draft=_pathSource!.CreateEditPreview();
            var a=DocumentAt(_nodeStart); var b=DocumentAt(p);
            var origin=_lineEndpoint>=0?_lineAnchor:_activeHandle!.Value.Position;
            var target=new XyvPoint(origin.X+b.X-a.X,origin.Y+b.Y-a.Y);
            if (_lineEndpoint>=0) draft.MoveLineEndpoint(_selected,_lineEndpoint,Snap(target));
            else
            {
                var h=_activeHandle!.Value;
                draft.MovePathHandle(_selected,h.Segment,h.Slot,h.IsAnchor?Snap(target):SnapEnabled?XyvSnap.Grid(target,_camera.MajorGridStep/5):target);
            }
            _pathPreview=draft; _gestureDrawing=draft.Visual as XyvNativeScene; InvalidateVisual();
        }
        catch(Exception ex) { _pathPreview=null; _gestureDrawing=null; _snapHit=null; EditError?.Invoke(ex.Message); }
        return true;
    }
    private bool SpecialRelease(Point p,IPointer pointer)
    {
        if(_pathPointer!=pointer) return false;
        SpecialMove(p,pointer); var draft=_pathPreview; _pathPointer=null; _pathPreview=null; _gestureDrawing=null; _snapHit=null; _lineEndpoint=-1;
        _releasePathCapture=true;
        try { if(pointer.Captured==this) pointer.Capture(null); } finally { _releasePathCapture=false; }
        if(draft is { CanUndo:true }) EditCommitted?.Invoke(draft,_selected);
        InvalidateVisual(); return true;
    }
    private void CancelPathInteraction()
    {
        var pointer=_pathPointer; _pathPointer=null; _pathSource=null; _pathPreview=null; _penPoints.Clear(); _lineEndpoint=-1;
        if(pointer is not null && pointer.Captured==this) pointer.Capture(null);
    }
}