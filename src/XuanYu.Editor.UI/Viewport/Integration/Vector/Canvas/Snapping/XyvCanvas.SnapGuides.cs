using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private static readonly Pen SnapGuidePen = new(Brushes.SeaGreen, 1);
    private static readonly Pen SnapAnchorPen = new(EditorTheme.Accent, 1);

    private void DrawSnapMarker(DrawingContext c)
    {
        if (!SnapEnabled) return;
        DrawSelectedSnapAnchors(c);
        if (_snapHit is not { } hit) return;
        var p = Project(hit.Point.X,hit.Point.Y);
        if (hit.XGuide is { } x)
        {
            var target = Project(x.X,x.Y);
            c.DrawLine(SnapGuidePen,new(target.X,Plot.Top),new(target.X,Plot.Bottom));
            c.DrawEllipse(EditorTheme.PanelBg,SnapGuidePen,HandleRect(target,7));
        }
        if (hit.YGuide is { } y)
        {
            var target = Project(y.X,y.Y);
            c.DrawLine(SnapGuidePen,new(Plot.Left,target.Y),new(Plot.Right,target.Y));
            c.DrawEllipse(EditorTheme.PanelBg,SnapGuidePen,HandleRect(target,7));
        }
        var pen = hit.Vertex || hit.XGuide is not null || hit.YGuide is not null ? SnapGuidePen : SnapAnchorPen;
        c.DrawRectangle(EditorTheme.PanelBg,pen,HandleRect(p,8));
        c.DrawLine(pen,new(p.X-6,p.Y),new(p.X+6,p.Y));
        c.DrawLine(pen,new(p.X,p.Y-6),new(p.X,p.Y+6));
    }

    private void DrawSelectedSnapAnchors(DrawingContext c)
    {
        if (_tool is XyvTool.Nodes or XyvTool.Pen || _interactionDocument is null ||
            _gestureSource is not null && XyvObjectGesture.IsDrawing(_gestureTool)) return;
        var doc = _gesturePreview ?? _interactionDocument;
        foreach (var item in doc.Tree)
        {
            if (item.Kind == "g" || doc.LayerBounds(item.Index) is null ||
                !_objectSelection.Any(i => IsWithin(doc,item.Index,i))) continue;
            foreach (var anchor in doc.GeometryVertices(item.Index))
            {
                var p = Project(anchor.X,anchor.Y);
                if (Plot.Contains(p)) c.DrawRectangle(EditorTheme.PanelBg,SnapAnchorPen,HandleRect(p,5));
            }
            if (doc.LayerBounds(item.Index) is { } b)
            {
                var p = Project(b.Center.X,b.Center.Y);
                if (Plot.Contains(p)) c.DrawEllipse(EditorTheme.PanelBg,SnapAnchorPen,HandleRect(p,7));
            }
        }
    }
}