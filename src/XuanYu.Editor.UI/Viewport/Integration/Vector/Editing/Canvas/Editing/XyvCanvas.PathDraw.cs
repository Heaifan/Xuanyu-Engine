using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private XyvPathHandle? HitPathHandle(XyvDocument doc,Point p)
    {
        foreach(var h in doc.PathHandles(_selected).Where(h=>h.IsVisible).OrderByDescending(h=>h.IsAnchor))
            if(HandleRect(Project(h.Position.X,h.Position.Y),12).Contains(p)) return h;
        return null;
    }
    private void DrawNodes(DrawingContext c)
    {
        var doc=_pathPreview??_interactionDocument;
        if(doc is null || _selected<0 || _selected>=doc.Layers.Count) return;
        IReadOnlyList<XyvPathHandle> handles;
        try { handles=doc.PathHandles(_selected); } catch(InvalidDataException) { return; }
        XyvPathHandle? prior=null;
        foreach(var segment in handles.GroupBy(h=>h.Segment))
        {
            var anchor=segment.Last(); var controls=segment.Where(h=>!h.IsAnchor).ToArray();
            for(int j=0;j<controls.Length;j++)
            {
                var from=j==0 && prior is { } start?start.Position:anchor.Position;
                if(!controls[j].IsVisible) continue;
                var to=controls[j].Position;
                c.DrawLine(SelectionPen,Project(from.X,from.Y),Project(to.X,to.Y));
            }
            prior=anchor;
        }
        foreach(var h in handles.Where(h=>h.IsVisible))
        {
            var p=Project(h.Position.X,h.Position.Y);
            var fill=_activeHandle is { } a && a.Segment==h.Segment && a.Slot==h.Slot?EditorTheme.Accent:EditorTheme.PanelBg;
            if(h.IsAnchor) c.DrawRectangle(fill,SelectionPen,HandleRect(p,8));
            else c.DrawEllipse(fill,SelectionPen,HandleRect(p,7));
        }
    }
    private void DrawPivot(DrawingContext c,XyvPoint pivot)
    {
        var p=Project(pivot.X,pivot.Y);
        c.DrawEllipse(null,SelectionPen,HandleRect(p,10));
        c.DrawLine(SelectionPen,new(p.X-8,p.Y),new(p.X+8,p.Y));
        c.DrawLine(SelectionPen,new(p.X,p.Y-8),new(p.X,p.Y+8));
    }
    private bool SpecialKey(Key key)
    {
        if(!_editingEnabled || _pathPointer is not null) return false;
        try
        {
            if(_tool==XyvTool.Pen && key==Key.Enter) { FinishPen(false); return true; }
            if(_tool!=XyvTool.Nodes || _activeHandle is not { IsAnchor:true } h || key is not (Key.Insert or Key.Delete or Key.C or Key.S)) return false;
            var source=GetEditSource?.Invoke(); if(source is null) return true;
            var draft=source.CreateEditPreview();
            if(key==Key.Insert) draft.SplitPath(_selected,h.Segment);
            else if(key==Key.Delete) draft.DeletePathAnchor(_selected,h.Segment);
            else { RunAnchorMode(key==Key.S?XyvAnchorMode.Smooth:XyvAnchorMode.Straight); return true; }
            _activeHandle=null; EditCommitted?.Invoke(draft,_selected); return true;
        }
        catch(Exception ex) { EditError?.Invoke(ex.Message); return true; }
    }
    private void DrawSelection(DrawingContext context)
    {
        DrawObjectSelection(context);
        if (!_editingEnabled) return;
        DrawEditingSelection(context);
        DrawSnapMarker(context);
    }
    private void DrawEditingSelection(DrawingContext context)
    {
        if(_tool==XyvTool.Pen) { DrawPen(context); return; }
        if (_objectSelection.Length > 1 && (_gesturePreview is null || !XyvObjectGesture.IsDrawing(_gestureTool))) return;
        var document = _pathPreview ?? _gesturePreview ?? _interactionDocument;
        if (DrawLineEndpoints(context,document)) return;
        if(_tool==XyvTool.Nodes) { DrawNodes(context); return; }
        int index = _gesturePreview is not null && XyvObjectGesture.IsDrawing(_gestureTool) ? document!.Layers.Count - 1 : _selected;
        if (document is null || index < 0 || index >= document.Layers.Count || document.SelectionFrame(index) is not { } frame) return;
        DrawSelectionFrame(context, frame);
        if(document.Pivot(index) is { } pivot) DrawPivot(context,pivot);
    }
}