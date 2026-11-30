using System.Numerics;
using Avalonia;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvNativeNode
{
    public Matrix3x2 Matrix { get; init; } = Matrix3x2.Identity;
    public bool IsGroup { get; init; }
    public bool Hidden { get; init; }
    public bool ShapeVisible { get; init; } = true;
    public Geometry? Shape { get; init; }
    public IBrush? Fill { get; init; }
    public IPen? Pen { get; init; }
    public XyvNativeNode[] Children { get; init; } = [];
    public Geometry? Clip { get; init; }
    public double Opacity { get; init; } = 1;
    public BlurEffect? Effect { get; init; }
    public Rect? FilterRegion { get; init; }
    public bool MergeSource { get; init; }
    public Rect? Bounds { get; private set; }
    private Rect? _contentBounds;
    public Rect? ParentBounds => Bounds is { } b ? Map(b, Matrix) : null;

    public void Measure()
    {
        MeasureGeometry();
        Rect? bounds = ShapeVisible && Shape is { } g && (Fill is not null || Pen is not null)
            ? Pen is { } pen ? g.GetRenderBounds(pen) : g.Bounds : null;
        foreach (var child in Children)
            if (child.ParentBounds is { } b) bounds = bounds is { } a ? a.Union(b) : b;
        _contentBounds = bounds;
        if (bounds is not null && FilterRegion is { } filter) bounds = filter;
        if (bounds is { } visual && Clip is { } clip) bounds = visual.Intersect(clip.Bounds);
        Bounds = !Hidden && Opacity > 0 && bounds is { Width: > 0, Height: > 0 } ? bounds : null;
    }

    public void Draw(DrawingContext c, IReadOnlyList<XyvNativeNode>? path = null, int depth = 0, bool focus = false, double dim = 1, IReadOnlySet<XyvNativeNode>? keep = null, double outside = .25)
    {
        if (Bounds is not { } b) return;
        using var transform = c.PushTransform(AvaloniaMatrix(Matrix));
        // 常量 alpha 遮罩先隔离组再合成，避免每个子图元分别应用整体透明度。
        double alpha = Opacity * dim;
        using var opacity = alpha < 1 ? c.PushOpacityMask(new SolidColorBrush(Colors.White, alpha), b) : default;
        using var clip = Clip is { } geometry ? c.PushGeometryClip(geometry) : default;
        using var region = FilterRegion is { } rect ? c.PushClip(rect) : default;
        if (Effect is { } blur)
        {
            using (c.PushEffect(blur, _contentBounds!.Value)) DrawContent(c,path,depth,focus,keep,outside);
            if (MergeSource) DrawContent(c,path,depth,focus,keep,outside);
        }
        else DrawContent(c,path,depth,focus,keep,outside);
    }
    private void DrawContent(DrawingContext c,IReadOnlyList<XyvNativeNode>? path,int depth,bool focus,IReadOnlySet<XyvNativeNode>? keep,double outside)
    {
        if (ShapeVisible && Shape is { } shape) c.DrawGeometry(Fill, Pen, shape);
        if (keep is not null)
        {
            foreach (var child in Children)
                if (keep.Contains(child)) child.Draw(c, keep: keep, outside: outside);
                else if (outside > 0) child.Draw(c, dim: outside);
        }
        else if (path is not null && depth < path.Count)
        {
            var target = path[depth];
            if (!focus) target.Draw(c,path,depth+1);
            else foreach (var child in Children)
                if (ReferenceEquals(child, target)) child.Draw(c,path,depth+1,true);
                else child.Draw(c, dim: .25);
        }
        else foreach (var child in Children) child.Draw(c);
    }

    public bool Local(Point p, out Point local)
    {
        local = default;
        if (Bounds is null || !Matrix3x2.Invert(Matrix, out var inverse)) return false;
        local = Transform(p, inverse);
        return Clip is null || Clip.FillContains(local);
    }
    public bool Hit(Point p)
    {
        if (!Local(p, out var local)) return false;
        if (ShapeVisible && Shape is { } g && (Fill is not null && g.FillContains(local) || Pen is { } pen && g.StrokeContains(pen, local))) return true;
        return Children.Any(child => child.Hit(local));
    }
    internal static Matrix AvaloniaMatrix(Matrix3x2 m) => new(m.M11,m.M12,m.M21,m.M22,m.M31,m.M32);
    private static Point Transform(Point p, Matrix3x2 m)
    {
        var v = Vector2.Transform(new((float)p.X,(float)p.Y), m); return new(v.X,v.Y);
    }
    internal static Rect Map(Rect b, Matrix3x2 m)
    {
        Point[] p = [Transform(b.TopLeft,m),Transform(b.TopRight,m),Transform(b.BottomLeft,m),Transform(b.BottomRight,m)];
        return new Rect(new Point(p.Min(x=>x.X),p.Min(x=>x.Y)),new Point(p.Max(x=>x.X),p.Max(x=>x.Y)));
    }
}