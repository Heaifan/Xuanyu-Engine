using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private void BeginPen(XyvDocument source,Point p,IPointer pointer)
    {
        if(_penPoints.Count>=2 && HandleRect(Project(_penPoints[0].Anchor.X,_penPoints[0].Anchor.Y),14).Contains(p))
        { FinishPen(true); return; }
        _pathSource??=source; var point=Snap(DocumentAt(p)); _penPoints.Add((point,point));
        _pathPointer=pointer; pointer.Capture(this); InvalidateVisual();
    }
    private static string PenData(IReadOnlyList<(XyvPoint Anchor,XyvPoint Out)> points,bool closed)
    {
        if(points.Count==0) return "";
        string P(XyvPoint p)=>FormattableString.Invariant($"{p.X} {p.Y}");
        string data="M "+P(points[0].Anchor);
        int count=points.Count+(closed?1:0);
        for(int i=1;i<count;i++)
        {
            var a=points[i-1]; var b=points[i%points.Count];
            if(a.Anchor==a.Out && b.Anchor==b.Out) { if(i<points.Count) data+=" L "+P(b.Anchor); }
            else data+=" C "+P(a.Out)+" "+P(new(2*b.Anchor.X-b.Out.X,2*b.Anchor.Y-b.Out.Y))+" "+P(b.Anchor);
        }
        return closed?data+" Z":data;
    }
    private void FinishPen(bool closed)
    {
        if(_penPoints.Count<2 || _pathSource is not { } source) return;
        var draft=source.CreateEditPreview(); draft.AddPath(PenData(_penPoints,closed),closed);
        CancelGesture(); EditCommitted?.Invoke(draft,draft.Layers.Count-1); SetTool(XyvTool.Select);
    }
    private void DrawPen(DrawingContext c)
    {
        if(_penPoints.Count==0) return;
        var points=_penPoints.Select(p=>
        {
            var a=Project(p.Anchor.X,p.Anchor.Y); var b=Project(p.Out.X,p.Out.Y);
            return (new XyvPoint(a.X,a.Y),new XyvPoint(b.X,b.Y));
        }).ToArray();
        if(points.Length>1) c.DrawGeometry(null,SelectionPen,StreamGeometry.Parse(PenData(points,false)));
        foreach(var (a,b) in points)
        {
            var p=new Point(a.X,a.Y); var q=new Point(b.X,b.Y);
            c.DrawLine(SelectionPen,p,q); c.DrawRectangle(EditorTheme.PanelBg,SelectionPen,HandleRect(p,7));
            if(p!=q) c.DrawEllipse(EditorTheme.PanelBg,SelectionPen,HandleRect(q,6));
        }
        var last=points[^1].Item1;
        if(_hasMouse && _pathPointer is null)
        {
            var p=_snapHit is { } hit && SnapEnabled?Project(hit.Point.X,hit.Point.Y):_mouse;
            c.DrawLine(SelectionPen,new(last.X,last.Y),p);
        }
    }
}