using System.Numerics;

namespace XuanYu.Editor.Xyv;

public enum XyvHandle { None, TopLeft, Top, TopRight, Right, BottomRight, Bottom, BottomLeft, Left, Rotate }

public static class XyvResizeGesture
{
    public static XyvPoint HandlePoint(XyvBounds b, XyvHandle handle) => handle switch
    {
        XyvHandle.TopLeft => new(b.Left, b.Top), XyvHandle.Top => new(b.Center.X, b.Top),
        XyvHandle.TopRight => new(b.Right, b.Top), XyvHandle.Right => new(b.Right, b.Center.Y),
        XyvHandle.BottomRight => new(b.Right, b.Bottom), XyvHandle.Bottom => new(b.Center.X, b.Bottom),
        XyvHandle.BottomLeft => new(b.Left, b.Bottom), XyvHandle.Left => new(b.Left, b.Center.Y),
        _ => b.Center
    };

    public static XyvDocument Preview(XyvDocument source, int index, XyvHandle handle,
        XyvPoint start, XyvPoint end, bool uniform, bool centered)
    {
        var draft = source.CreateEditPreview();
        if (source.SelectionFrame(index) is not { } frame) return draft;
        var b = frame.Bounds;
        var moving = HandlePoint(b, handle);
        var center = b.Center;
        var anchor = centered ? center : new XyvPoint(2 * center.X - moving.X, 2 * center.Y - moving.Y);
        var a = frame.Local(start); var z = frame.Local(end);
        double w = moving.X - anchor.X, h = moving.Y - anchor.Y;
        double x = Math.Abs(w) > 1e-7 ? 1 + (z.X - a.X) / w : 1;
        double y = Math.Abs(h) > 1e-7 ? 1 + (z.Y - a.Y) / h : 1;
        if (uniform)
        {
            double ratio = Math.Abs(w) <= 1e-7 ? y : Math.Abs(h) <= 1e-7 ? x :
                Math.Abs(x - 1) >= Math.Abs(y - 1) ? x : y;
            x = y = ratio;
        }
        var scale = Matrix3x2.CreateScale((float)Math.Clamp(x, .001, 1000),
            (float)Math.Clamp(y, .001, 1000), new((float)anchor.X, (float)anchor.Y));
        if (scale.IsIdentity) return draft;
        Matrix3x2.Invert(frame.LocalToDocument, out var inverse);
        draft.TransformLayer(index, inverse * scale * frame.LocalToDocument);
        return draft;
    }
}