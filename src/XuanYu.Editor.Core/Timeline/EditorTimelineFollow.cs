using System.Numerics;

namespace XuanYu.Editor.Timeline;

public static class EditorTimelineFollow
{
    public static T CenteredStart<T>(T position, T span, T maximumStart) where T : INumber<T> =>
        T.Clamp(position - span / (T.One + T.One), T.Zero, maximumStart);
    public static T AdvanceEdge<T>(T start, T span, T maximumStart, double fraction, double elapsed)
        where T : INumber<T>
    {
        const double edge = .06;
        double strength = fraction < edge ? -Math.Clamp((edge - fraction) / edge, 0, 1) :
            fraction > 1 - edge ? Math.Clamp((fraction - 1 + edge) / edge, 0, 1) : 0;
        T delta = T.CreateChecked(strength) * span * T.CreateChecked(elapsed);
        // 曲线视图允许首尾留白，边缘滚动不应突然移除已有留白。
        if (delta > T.Zero) return T.Max(start, T.Min(maximumStart, start + delta));
        if (delta < T.Zero) return T.Min(start, T.Max(T.Zero, start + delta));
        return start;
    }
}