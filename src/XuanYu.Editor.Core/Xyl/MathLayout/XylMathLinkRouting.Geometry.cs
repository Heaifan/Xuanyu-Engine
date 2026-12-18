namespace XuanYu.Editor.Xyl;

public static partial class XylMathLinkRouting
{
    private static bool Clear(XylLinkPoint[] points, IReadOnlyList<XylLinkArea> areas, int source, int target)
    {
        for (int i = 1; i < points.Length; i++)
        {
            var a = points[i - 1]; var b = points[i];
            for (int j = 0; j < areas.Count; j++)
            {
                // 仅允许首尾线段进入各自的端口，不允许中间线段穿过节点。
                if (i == 1 && j == source || i == points.Length - 1 && j == target) continue;
                var r = areas[j];
                if (Math.Min(a.X, b.X) < r.Right + 4 && Math.Max(a.X, b.X) > r.Left - 4 &&
                    Math.Min(a.Y, b.Y) < r.Bottom + 4 && Math.Max(a.Y, b.Y) > r.Top - 4) return false;
            }
        }
        return true;
    }

    private static IEnumerable<(XylLinkPoint A, XylLinkPoint B)> Segments(XylLinkPoint[] points)
    {
        for (int i = 1; i < points.Length; i++)
            if (points[i - 1] != points[i]) yield return (points[i - 1], points[i]);
    }

    private static double Length((XylLinkPoint A, XylLinkPoint B) s) => Math.Abs(s.A.X - s.B.X) + Math.Abs(s.A.Y - s.B.Y);

    private static double Overlap((XylLinkPoint A, XylLinkPoint B) a, (XylLinkPoint A, XylLinkPoint B) b)
    {
        if (a.A.Y == a.B.Y && b.A.Y == b.B.Y && a.A.Y == b.A.Y)
            return Shared(a.A.X, a.B.X, b.A.X, b.B.X);
        if (a.A.X == a.B.X && b.A.X == b.B.X && a.A.X == b.A.X)
            return Shared(a.A.Y, a.B.Y, b.A.Y, b.B.Y);
        return 0;
    }

    private static double Shared(double a, double b, double c, double d) =>
        Math.Max(0, Math.Min(Math.Max(a, b), Math.Max(c, d)) - Math.Max(Math.Min(a, b), Math.Min(c, d)));
}