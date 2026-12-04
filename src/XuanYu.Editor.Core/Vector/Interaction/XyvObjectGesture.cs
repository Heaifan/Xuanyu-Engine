using System.Numerics;

namespace XuanYu.Editor.Xyv;

public enum XyvTool { Select, Rectangle, Circle, Line, Move, Rotate, Scale, Nodes, Pen, Pivot }

public static class XyvObjectGesture
{
    public static XyvDocument Preview(XyvDocument source, XyvTool tool, int index,
        XyvPoint start, XyvPoint end, bool snapRotation = false)
    {
        var draft = source.CreateEditPreview();
        float dx = (float)(end.X - start.X), dy = (float)(end.Y - start.Y);
        switch (tool)
        {
            case XyvTool.Rectangle:
                if (dx == 0 || dy == 0) return draft;
                draft.AddRectangle((float)Math.Min(start.X, end.X), (float)Math.Min(start.Y, end.Y),
                    Math.Abs(dx), Math.Abs(dy)); break;
            case XyvTool.Circle:
                if (dx == 0 && dy == 0) return draft;
                draft.AddCircle((float)start.X, (float)start.Y, MathF.Sqrt(dx * dx + dy * dy)); break;
            case XyvTool.Line:
                if (dx == 0 && dy == 0) return draft;
                draft.AddLine((float)start.X, (float)start.Y, (float)end.X, (float)end.Y); break;
            default:
                var center = source.Pivot(index) ?? source.LayerBounds(index)?.Center ?? start;
                var delta = Delta(tool, center, start, end, snapRotation);
                if (tool == XyvTool.Scale) draft.ScaleLayer(index,delta); else draft.TransformLayer(index,delta);
                break;
        }
        if (IsDrawing(tool)) draft.PlaceNewLayerInDocumentSpace(draft.Layers.Count - 1);
        return draft;
    }

    public static XyvSelectionFrame? GroupFrame(XyvDocument document, IReadOnlyList<int> indices)
    {
        var bounds = indices.Select(document.LayerBounds).OfType<XyvBounds>().ToArray();
        if (bounds.Length == 0) return null;
        return new(new(bounds.Min(b=>b.Left),bounds.Min(b=>b.Top),bounds.Max(b=>b.Right),bounds.Max(b=>b.Bottom)),Matrix3x2.Identity);
    }

    public static XyvDocument Preview(XyvDocument source, XyvTool tool, IReadOnlyList<int> indices,
        XyvPoint start, XyvPoint end, bool snapRotation = false)
    {
        if (indices.Count == 1) return Preview(source,tool,indices[0],start,end,snapRotation);
        var draft = source.CreateEditPreview();
        if (GroupFrame(source,indices) is not { } frame) return draft;
        draft.TransformLayers(indices,Delta(tool,frame.Center,start,end,snapRotation),lockStroke:tool==XyvTool.Scale);
        return draft;
    }

    public static bool IsDrawing(XyvTool tool) => tool is XyvTool.Rectangle or XyvTool.Circle or XyvTool.Line;

    private static Matrix3x2 Delta(XyvTool tool, XyvPoint center, XyvPoint start, XyvPoint end, bool snapRotation)
    {
        var pivot = new Vector2((float)center.X, (float)center.Y);
        var a = new Vector2((float)(start.X - center.X), (float)(start.Y - center.Y));
        var b = new Vector2((float)(end.X - center.X), (float)(end.Y - center.Y));
        if (tool is XyvTool.Move or XyvTool.Select)
            return Matrix3x2.CreateTranslation((float)(end.X - start.X), (float)(end.Y - start.Y));
        if (a.LengthSquared() == 0 || a == b) return Matrix3x2.Identity;
        if (tool != XyvTool.Rotate)
            return Matrix3x2.CreateScale(Math.Clamp(b.Length() / a.Length(), .001f, 1000f), pivot);
        float angle = MathF.Atan2(b.Y, b.X) - MathF.Atan2(a.Y, a.X);
        if (snapRotation) angle = MathF.Round(angle / (MathF.PI / 12)) * (MathF.PI / 12);
        return Matrix3x2.CreateRotation(angle, pivot);
    }
}