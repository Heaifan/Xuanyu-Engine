namespace XuanYu.Editor.Xyv;

public readonly record struct XyvSnapResult(XyvPoint Point, bool Vertex)
{
    public XyvPoint? XGuide { get; init; }
    public XyvPoint? YGuide { get; init; }
}

public static class XyvSnap
{
    public static XyvPoint Grid(XyvPoint point, double step) =>
        new(Math.Round(point.X / step) * step, Math.Round(point.Y / step) * step);

    public static XyvSnapResult Point(XyvPoint point, double step, double scale, IReadOnlyList<XyvPoint> targets) =>
        Move(point,point,[point],targets,step,scale).Hit;

    public static (XyvPoint End, XyvSnapResult Hit) Move(XyvPoint start, XyvPoint end,
        IReadOnlyList<XyvPoint> moving, IReadOnlyList<XyvPoint> targets, double step, double scale)
    {
        if (moving.Count == 0) moving = [start];
        var delta = new XyvPoint(end.X-start.X, end.Y-start.Y);
        double limit = 10 / scale;
        double best = limit * limit, bestX = limit, bestY = limit;
        (XyvPoint Source, XyvPoint Target)? pair = null, xPair = null, yPair = null;
        foreach (var vertex in moving)
        {
            var p = Add(vertex,delta);
            foreach (var target in targets)
            {
                double d = DistanceSquared(p,target);
                if (d <= best) { best = d; pair = (p,target); }
                double dx = Math.Abs(p.X-target.X), dy = Math.Abs(p.Y-target.Y);
                if (dx <= bestX) { bestX = dx; xPair = (p,target); }
                if (dy <= bestY) { bestY = dy; yPair = (p,target); }
            }
        }
        // 完整点对点命中优先；否则 X/Y 可分别对齐不同目标。
        if (pair is { } exact)
            return (Add(end,Subtract(exact.Target,exact.Source)),
                new(exact.Target,true) { XGuide=exact.Target,YGuide=exact.Target });
        var anchor = moving.MinBy(p => DistanceSquared(p,start));
        var moved = Add(anchor,delta);
        var correction = Subtract(Grid(moved,step),moved);
        if (xPair is { } x) correction = correction with { X=x.Target.X-x.Source.X };
        if (yPair is { } y) correction = correction with { Y=y.Target.Y-y.Source.Y };
        var marker = xPair?.Source ?? yPair?.Source ?? moved;
        return (Add(end,correction),new(Add(marker,correction),false)
            { XGuide=xPair?.Target,YGuide=yPair?.Target });
    }

    private static XyvPoint Add(XyvPoint a, XyvPoint b) => new(a.X+b.X,a.Y+b.Y);
    private static XyvPoint Subtract(XyvPoint a, XyvPoint b) => new(a.X-b.X,a.Y-b.Y);
    private static double DistanceSquared(XyvPoint a, XyvPoint b) =>
        (a.X-b.X)*(a.X-b.X)+(a.Y-b.Y)*(a.Y-b.Y);
}