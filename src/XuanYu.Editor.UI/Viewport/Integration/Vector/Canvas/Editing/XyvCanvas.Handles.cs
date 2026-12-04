using Avalonia;
using Avalonia.Media;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvCanvas
{
    private static readonly Pen SelectionPen = new(EditorTheme.Accent, 1.5);
    private static readonly XyvHandle[] ResizeHandles = [XyvHandle.TopLeft, XyvHandle.Top, XyvHandle.TopRight,
        XyvHandle.Right, XyvHandle.BottomRight, XyvHandle.Bottom, XyvHandle.BottomLeft, XyvHandle.Left];

    private Point FramePoint(XyvSelectionFrame frame, XyvHandle handle)
    {
        var p = frame.Project(XyvResizeGesture.HandlePoint(frame.Bounds, handle));
        return Project(p.X, p.Y);
    }

    private Point RotationHandle(XyvSelectionFrame frame)
    {
        var top = FramePoint(frame, XyvHandle.Top);
        var bottom = FramePoint(frame, XyvHandle.Bottom);
        double x = top.X - bottom.X, y = top.Y - bottom.Y;
        double length = Math.Sqrt(x * x + y * y);
        return length < .01 ? new(top.X, top.Y - 20) : new(top.X + x * 20 / length, top.Y + y * 20 / length);
    }

    private XyvHandle HitHandle(Point pointer)
    {
        var doc = _interactionDocument;
        if (_objectSelection.Length > 1 || doc is null || _selected < 0 || _selected >= doc.Layers.Count ||
            doc.IsLayerEditLocked(_selected) || doc.SelectionFrame(_selected) is not { } frame) return XyvHandle.None;
        if (HandleRect(RotationHandle(frame), 12).Contains(pointer)) return XyvHandle.Rotate;
        foreach (var handle in ResizeHandles)
            if (HandleRect(FramePoint(frame, handle), 10).Contains(pointer)) return handle;
        return XyvHandle.None;
    }

    private void DrawSelectionFrame(DrawingContext context, XyvSelectionFrame frame)
    {
        var points = new[] { XyvHandle.TopLeft, XyvHandle.TopRight, XyvHandle.BottomRight, XyvHandle.BottomLeft }
            .Select(h => FramePoint(frame, h)).ToArray();
        for (int i = 0; i < points.Length; i++)
            context.DrawLine(SelectionPen, points[i], points[(i + 1) % points.Length]);
        if (_tool != XyvTool.Select || _gestureSource is not null) return;
        if (_interactionDocument is { } doc && _selected>=0 && _selected<doc.Layers.Count && doc.IsLayerEditLocked(_selected)) return;
        var rotation = RotationHandle(frame);
        context.DrawLine(SelectionPen, FramePoint(frame, XyvHandle.Top), rotation);
        context.DrawEllipse(EditorTheme.PanelBg, SelectionPen, HandleRect(rotation, 9));
        foreach (var handle in ResizeHandles)
            context.DrawRectangle(EditorTheme.PanelBg, SelectionPen, HandleRect(FramePoint(frame, handle), 7));
        var c = frame.Center;
        var p = Project(c.X, c.Y);
        context.DrawLine(SelectionPen, new(p.X - 5, p.Y), new(p.X + 5, p.Y));
        context.DrawLine(SelectionPen, new(p.X, p.Y - 5), new(p.X, p.Y + 5));
    }

    private static Rect HandleRect(Point p, double size) => new(p.X - size / 2, p.Y - size / 2, size, size);
    private static bool IsWithin(XyvDocument doc,int hit,int selected)
    {
        var tree=doc.Tree;
        for(int i=hit;i>=0;i=tree[i].Parent) if(i==selected) return true;
        return false;
    }
}