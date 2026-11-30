namespace XuanYu.World.Zoc;

internal sealed class ZocRaster(double step)
{
    public HashSet<ZocCell> Cells { get; } = [];

    public void Disk(ZocPoint a, double radius)
    {
        Paint(a.X - radius, a.Y - radius, a.X + radius, a.Y + radius,
            p => DistanceSquared(p, a) <= radius * radius);
    }

    public void Capsule(ZocPoint a, ZocPoint b, double radius)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y;
        double lengthSquared = dx * dx + dy * dy;
        if (lengthSquared == 0) return;
        Paint(Math.Min(a.X, b.X) - radius, Math.Min(a.Y, b.Y) - radius,
            Math.Max(a.X, b.X) + radius, Math.Max(a.Y, b.Y) + radius, p =>
            {
                double t = Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy)
                    / lengthSquared, 0, 1);
                return DistanceSquared(p, new(a.X + t * dx, a.Y + t * dy))
                    <= radius * radius;
            });
    }

    public void Triangle(ZocPoint a, ZocPoint b, ZocPoint c)
    {
        double orientation = Cross(a, b, c);
        if (orientation == 0) return;
        Paint(Math.Min(a.X, Math.Min(b.X, c.X)), Math.Min(a.Y, Math.Min(b.Y, c.Y)),
            Math.Max(a.X, Math.Max(b.X, c.X)), Math.Max(a.Y, Math.Max(b.Y, c.Y)), p =>
            {
                double ab = Cross(a, b, p), bc = Cross(b, c, p), ca = Cross(c, a, p);
                return orientation > 0 ? ab >= 0 && bc >= 0 && ca >= 0 :
                    ab <= 0 && bc <= 0 && ca <= 0;
            });
    }

    private void Paint(double minX, double minY, double maxX, double maxY,
        Func<ZocPoint, bool> contains)
    {
        // 固定世界网格的单元中心采样，负坐标也使用同一网格。
        long x0 = checked((long)Math.Ceiling(minX / step - 0.5));
        long y0 = checked((long)Math.Ceiling(minY / step - 0.5));
        long x1 = checked((long)Math.Floor(maxX / step - 0.5));
        long y1 = checked((long)Math.Floor(maxY / step - 0.5));
        for (long y = y0; y <= y1; y++)
            for (long x = x0; x <= x1; x++)
            {
                if (contains(new ZocPoint((x + 0.5) * step, (y + 0.5) * step)))
                    Cells.Add(new ZocCell(x, y));
            }
    }

    private static double DistanceSquared(ZocPoint a, ZocPoint b)
    {
        double dx = a.X - b.X, dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }

    private static double Cross(ZocPoint a, ZocPoint b, ZocPoint p) =>
        (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
}