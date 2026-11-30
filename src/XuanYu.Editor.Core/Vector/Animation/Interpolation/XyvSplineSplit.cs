namespace XuanYu.Editor.Xyv;

internal static class XyvSplineSplit
{
    internal static (double[] Left, double[] Right) At(double[] p, double x)
    {
        var start = new XyvPoint(0, 0); var end = new XyvPoint(1, 1);
        var c1 = new XyvPoint(p[0], p[1]); var c2 = new XyvPoint(p[2], p[3]);
        double lo = 0, hi = 1;
        for (int i = 0; i < 48; i++)
        {
            double t = (lo + hi) / 2;
            if (Split(start, c1, c2, end, t).Middle.X < x) lo = t; else hi = t;
        }
        var (a, d, m, e, c) = Split(start, c1, c2, end, (lo + hi) / 2);
        return (Normalize(a, d, start, m), Normalize(e, c, m, end));
    }
    private static (XyvPoint A, XyvPoint D, XyvPoint Middle, XyvPoint E, XyvPoint C) Split(
        XyvPoint a, XyvPoint b, XyvPoint c, XyvPoint d, double t)
    {
        var ab = Lerp(a, b, t); var bc = Lerp(b, c, t); var cd = Lerp(c, d, t);
        var left = Lerp(ab, bc, t); var right = Lerp(bc, cd, t);
        return (ab, left, Lerp(left, right, t), right, cd);
    }
    private static XyvPoint Lerp(XyvPoint a, XyvPoint b, double t) =>
        new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
    private static double[] Normalize(XyvPoint a, XyvPoint b, XyvPoint start, XyvPoint end)
    {
        // SVG keySplines 只能存储 [0,1]；极端交叉控制柄分割后可能需要裁剪。
        static double Ratio(double v, double origin, double end) => end == origin ? 0 : Math.Clamp((v - origin) / (end - origin), 0, 1);
        return [Ratio(a.X, start.X, end.X), Ratio(a.Y, start.Y, end.Y),
            Ratio(b.X, start.X, end.X), Ratio(b.Y, start.Y, end.Y)];
    }
}