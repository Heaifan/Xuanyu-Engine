using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private XyvSnapResult? _snapHit;
    private int _lineEndpoint = -1;
    private XyvPoint _lineAnchor;
    private XyvPoint[] _movingVertices = [], _snapTargets = [];
    private void BeginObjectSnap(XyvDocument source, XyvTool tool, int index)
    {
        _movingVertices = []; _snapTargets = []; _snapHit = null;
        if (!SnapEnabled) return;
        BeginMultiSnap(source);
    }
    private void BeginPointSnap(XyvDocument source, int excluded = -1, XyvPoint? point = null)
    {
        _snapHit = null;
        _snapTargets = SnapEnabled ? source.SnapVertices(excluded,point).ToArray() : [];
    }
    private XyvPoint Snap(XyvPoint p)
    {
        if (!SnapEnabled) return p;
        _snapHit = XyvSnap.Point(p, _camera.MajorGridStep/5, _camera.Scale, _snapTargets);
        return _snapHit.Value.Point;
    }
    private XyvPoint GestureEnd(Point pointer, XyvPoint start, bool constrained)
    {
        var end = DocumentAt(pointer);
        if (!SnapEnabled) return end;
        if (XyvObjectGesture.IsDrawing(_gestureTool)) return Snap(end);
        if (_gestureTool is XyvTool.Move or XyvTool.Select)
        {
            var result = XyvSnap.Move(start,end,_movingVertices,_snapTargets,_camera.MajorGridStep/5,_camera.Scale);
            _snapHit = result.Hit; return result.End;
        }
        if (_gestureTool != XyvTool.Scale || _gestureHandle == XyvHandle.None || constrained) return end;
        var frame = _gestureSource!.SelectionFrame(_gestureIndex)!.Value;
        var anchor = frame.Project(XyvResizeGesture.HandlePoint(frame.Bounds,_gestureHandle));
        var target = Snap(new(anchor.X+end.X-start.X,anchor.Y+end.Y-start.Y));
        if (_gestureHandle is XyvHandle.Top or XyvHandle.Bottom or XyvHandle.Left or XyvHandle.Right)
        {
            var local = frame.Local(target); var original = frame.Local(anchor);
            target = frame.Project(_gestureHandle is XyvHandle.Top or XyvHandle.Bottom
                ? new(original.X,local.Y) : new(local.X,original.Y));
            if (_snapHit is { } hit && hit.Point != target) _snapHit = null;
        }
        return new(start.X+target.X-anchor.X,start.Y+target.Y-anchor.Y);
    }
    private bool TryLineEndpoint(Point p, IPointer pointer)
    {
        if (_objectSelection.Length>1 || _tool is not (XyvTool.Select or XyvTool.Nodes) || _interactionDocument is not { } doc || _selected < 0 || doc.Tree[_selected].Kind != "line") return false;
        var vertices = doc.GeometryVertices(_selected);
        for (int i=0;i<vertices.Count;i++)
        {
            var v=vertices[i];
            if (!HandleRect(Project(v.X,v.Y),12).Contains(p)) continue;
            var source=GetEditSource?.Invoke(); if (source is null) return false;
            _lineEndpoint=i; _lineAnchor=v; _nodeStart=p; _pathSource=source; _pathPointer=pointer;
            BeginPointSnap(source,_selected,v); pointer.Capture(this); return true;
        }
        return false;
    }
    private bool DrawLineEndpoints(DrawingContext c, XyvDocument? doc)
    {
        if (_tool is not (XyvTool.Select or XyvTool.Nodes) || doc is null || _selected < 0 ||
            _selected >= doc.Tree.Count || doc.Tree[_selected].Kind != "line") return false;
        var points=doc.GeometryVertices(_selected);
        foreach (var v in points) c.DrawRectangle(EditorTheme.PanelBg,SelectionPen,HandleRect(Project(v.X,v.Y),8));
        return true;
    }
}