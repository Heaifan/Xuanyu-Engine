namespace XuanYu.Editor.Timeline;

public static class EditorTimeRuler
{
    public static double Step(double span, double pixels)
    {
        double target = span / Math.Max(1, pixels / 95);
        double power = Math.Pow(10, Math.Floor(Math.Log10(target))), scaled = target / power;
        return power * (scaled <= 1 ? 1 : scaled <= 2 ? 2 : scaled <= 5 ? 5 : 10);
    }

    public static IEnumerable<double> Ticks(double start, double span, double pixels)
    {
        double step = Step(span, pixels), end = start + span;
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

    public static IEnumerable<double> MinorTicks(double start, double span, double pixels)
    {
        double major = Step(span, pixels), minor = major / 5;
        if (minor / span * pixels < 8) yield break;
        double first = Math.Ceiling(start / minor);
        int count = (int)Math.Ceiling(span / minor);
        for (int i = 0; i <= count; i++)
        {
            double index = first + i, t = index * minor;
            if (t > start + span) break;
            if (t > start && index % 5 != 0) yield return t;
        }
    }
}