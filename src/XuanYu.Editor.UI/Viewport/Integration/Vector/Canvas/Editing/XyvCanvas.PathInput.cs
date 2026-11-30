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
    private XyvPoint Snap(XyvPoint p)
    {
        if(!SnapEnabled) return p;
        double step=_camera.MajorGridStep/5;
        return new(Math.Round(p.X/step)*step,Math.Round(p.Y/step)*step);
    }
    private XyvPoint GestureEnd(Point p)=>_gestureTool is XyvTool.Move or XyvTool.Select or XyvTool.Rectangle or XyvTool.Circle or XyvTool.Line
        ? Snap(DocumentAt(p)) : DocumentAt(p);
    private bool SpecialPress(Point p,PointerPressedEventArgs e)
    {
        if(_tool is not (XyvTool.Nodes or XyvTool.Pen or XyvTool.Pivot)) return false;
        try
        {
            var source=GetEditSource?.Invoke(); if(source is null) return true;
            if(_tool==XyvTool.Pen) { BeginPen(source,p,e.Pointer); return true; }
            if(_selected<0) { SelectionChanged?.Invoke(PickPreviewLayer(source, DocumentAt(p))); return true; }
            if(_tool==XyvTool.Pivot)
            {
                var draft=source.CreateEditPreview(); draft.SetPivot(_selected,Snap(DocumentAt(p)));
                EditCommitted?.Invoke(draft,_selected); SetTool(XyvTool.Select); return true;
            }
            var handle=HitPathHandle(source,p);
            if(handle is null) { SelectionChanged?.Invoke(PickPreviewLayer(source, DocumentAt(p))); _activeHandle=null; return true; }
            _activeHandle=handle; _nodeStart=p; _pathSource=source; _pathPointer=e.Pointer; _pathPointer.Capture(this);
        }
        catch(Exception ex) { EditError?.Invoke(ex.Message); }
        return true;
    }
    private bool SpecialMove(Point p,IPointer pointer)
    {
        if(_pathPointer!=pointer) { if(_tool==XyvTool.Pen) InvalidateVisual(); return false; }
        if(_tool==XyvTool.Pen) { var last=_penPoints[^1]; _penPoints[^1]=(last.Anchor,Snap(DocumentAt(p))); InvalidateVisual(); return true; }
        try
        {
            if (Math.Abs(p.X-_nodeStart.X)+Math.Abs(p.Y-_nodeStart.Y)<3) { _pathPreview=null; _gestureDrawing=null; InvalidateVisual(); return true; }
            var h=_activeHandle!.Value; var draft=_pathSource!.CreateEditPreview();
            var a=DocumentAt(_nodeStart); var b=DocumentAt(p);
            draft.MovePathHandle(_selected,h.Segment,h.Slot,Snap(new(h.Position.X+b.X-a.X,h.Position.Y+b.Y-a.Y)));
            _pathPreview=draft; _gestureDrawing=draft.Visual as XyvNativeScene; InvalidateVisual();
        }
        catch(Exception ex) { _pathPreview=null; _gestureDrawing=null; EditError?.Invoke(ex.Message); }
        return true;
    }
    private bool SpecialRelease(Point p,IPointer pointer)
    {
        if(_pathPointer!=pointer) return false;
        SpecialMove(p,pointer); var draft=_pathPreview; _pathPointer=null; _pathPreview=null; _gestureDrawing=null;
        _releasePathCapture=true;
        try { if(pointer.Captured==this) pointer.Capture(null); } finally { _releasePathCapture=false; }
        if(draft is { CanUndo:true }) EditCommitted?.Invoke(draft,_selected);
        InvalidateVisual(); return true;
    }
    private void CancelPathInteraction()
    {
        var pointer=_pathPointer; _pathPointer=null; _pathSource=null; _pathPreview=null; _penPoints.Clear();
        if(pointer is not null && pointer.Captured==this) pointer.Capture(null);
    }
}