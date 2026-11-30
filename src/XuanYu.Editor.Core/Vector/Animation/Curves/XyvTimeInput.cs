using System.Globalization;

namespace XuanYu.Editor.Xyv;

public static class XyvTimeInput
{
    public static bool TryParse(string? text, double duration, out double seconds)
    {
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds) || !double.IsFinite(seconds))
            return false;
        seconds = Math.Clamp(seconds, 0, duration);
        return true;
    }

    public static IEnumerable<double> Ticks(double start, double span, double pixels)
    {
        double target = span / Math.Max(1, pixels / 95);
        double power = Math.Pow(10, Math.Floor(Math.Log10(target))), scaled = target / power;
        double step = power * (scaled <= 1 ? 1 : scaled <= 2 ? 2 : scaled <= 5 ? 5 : 10);
        double end = start + span;
        yield return start;
        double first = Math.Ceiling(start / step);
        for (int i = 0; i <= (int)Math.Ceiling(span / step); i++)
        {
            double t = (first + i) * step;
            if (t >= end) break;
            if ((t - start) / span * pixels >= 45 && (end - t) / span * pixels >= 45) yield return t;
        }
        yield return end;
    }

    public static double Snap(double seconds, bool enabled, double secondsPerPixel,
        IEnumerable<double> ticks, IEnumerable<double> keys)
    {
        if (!enabled) return seconds;
        double best = seconds, distance = 10 * secondsPerPixel;
        foreach (double candidate in keys.Concat(ticks))
        {
            double error = Math.Abs(candidate - seconds);
            if (error >= distance) continue;
            best = candidate; distance = error;
        }
        return best;
    }

    public static double Step(double seconds, int direction, bool fine, double duration) =>
        Math.Clamp(Math.Round(seconds + direction * (fine ? .01 : .1), 9), 0, duration);
}