namespace XuanYu.Editor.Xyv;

public static class XyvAnimationEdgeScroll
{
    public static double Advance(double start, double span, double duration, double fraction, double elapsed)
    {
        if (span >= duration) return start;
        const double edge = .06;
        double strength = fraction < edge ? -Math.Clamp((edge - fraction) / edge, 0, 1) :
            fraction > 1 - edge ? Math.Clamp((fraction - 1 + edge) / edge, 0, 1) : 0;
        double delta = strength * span * elapsed;
        // 曲线适应视图允许首尾留白；到达边界时不把留白突然拉回。
        if (delta > 0) return Math.Max(start, Math.Min(duration - span, start + delta));
        if (delta < 0) return Math.Min(start, Math.Max(0, start + delta));
        return start;
    }
}