using System.Globalization;
using XuanYu.Editor.Timeline;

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

    public static IEnumerable<double> Ticks(double start, double span, double pixels) =>
        EditorTimeRuler.Ticks(start, span, pixels);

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