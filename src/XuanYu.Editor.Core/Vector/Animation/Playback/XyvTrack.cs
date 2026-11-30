using System.Globalization;

namespace XuanYu.Editor.Xyv;

internal sealed record XyvTrack(int Target, string Attribute, string? Transform, bool Color,
    double Begin, double Duration, double Repeat, bool Freeze, string Mode,
    double[][] Values, double[] Times, double[][] Splines, XyvPathMorph? Shape = null, XyvMotionPath? Motion = null)
{
    public double PreviewEnd => Begin + Duration * (double.IsPositiveInfinity(Repeat) ? 1 : Repeat);

    public string? Sample(double time) => Sample(time, Begin);

    internal string? Sample(double time, double begin)
    {
        double elapsed = time - begin;
        if (elapsed < 0) return null;
        double progress;
        if (time >= begin + Duration * Repeat)
        {
            if (!Freeze) return null;
            progress = Repeat % 1;
            if (progress == 0) progress = 1;
        }
        else progress = (elapsed % Duration) / Duration;
        int i = Array.FindLastIndex(Times, t => t <= progress);
        if (i >= Values.Length - 1 || Mode == "discrete") return Format(Values[i]);
        double u = SegmentWeight(i, progress);
        var a = Values[i]; var b = Values[i + 1];
        return Format(a.Select((x, j) => x * (1 - u) + b[j] * u).ToArray());
    }

    internal double SegmentWeight(int segment, double progress)
    {
        if (Mode == "discrete") return 0;
        double u = (progress - Times[segment]) / (Times[segment + 1] - Times[segment]);
        return Mode == "spline" ? Ease(u, Splines[segment]) : u;
    }

    private static double Ease(double x, double[] p)
    {
        static double Cubic(double t, double a, double b) =>
            3 * (1 - t) * (1 - t) * t * a + 3 * (1 - t) * t * t * b + t * t * t;
        if (x is 0 or 1) return x;
        double lo = 0, hi = 1;
        for (int i = 0; i < 28; i++)
        {
            double t = (lo + hi) / 2;
            if (Cubic(t, p[0], p[2]) < x) lo = t; else hi = t;
        }
        return Cubic((lo + hi) / 2, p[1], p[3]);
    }

    internal string Format(double[] value)
    {
        if (Shape is not null) return Shape.Format(value);
        if (Attribute == "visibility") return XyvTrackValues.FormatVisibility(value[0]);
        if (Color) return "#" + string.Concat(value.Select(v =>
            ((int)Math.Round(Math.Clamp(v, 0, 255), MidpointRounding.AwayFromZero)).ToString("x2", CultureInfo.InvariantCulture)));
        string text = string.Join(" ", value.Select(v => v.ToString("G17", CultureInfo.InvariantCulture)));
        return Transform is null ? text : $"{Transform}({text})";
    }
}