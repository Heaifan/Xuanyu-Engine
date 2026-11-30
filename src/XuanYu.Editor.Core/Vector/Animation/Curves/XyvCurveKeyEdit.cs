namespace XuanYu.Editor.Xyv;

public readonly record struct XyvCurveKeyLimits(XyvCurvePoint Original, double First, double Last,
    bool ValueEditable, double Minimum, double Maximum, bool Integer)
{
    public XyvCurvePoint Constrain(double seconds, double value)
    {
        if (!double.IsFinite(seconds) || !double.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!ValueEditable || value == Original.Value) value = Original.Value;
        else { value = Math.Clamp(value, Minimum, Maximum); if (Integer) value = Math.Round(value, MidpointRounding.AwayFromZero); }
        return new(Math.Clamp(seconds, First, Last), value);
    }
}

internal static class XyvCurveKeyEdit
{
    internal static XyvCurveKeyLimits Limits(XyvTrack t, int component, int key)
    {
        var series = XyvAnimationCurve.Build(t);
        var original = series[component].Keys[key];
        double first = original.Seconds, last = first;
        if (key > 0 && (t.Mode == "discrete" || key < t.Times.Length - 1))
        {
            double current = t.Times[key], prior = t.Times[key - 1];
            double next = key + 1 < t.Times.Length ? t.Times[key + 1] : 1;
            double lower = prior + Math.Min(1e-6, (current - prior) / 4);
            double upper = next - (key + 1 < t.Times.Length ? Math.Min(1e-6, (next - current) / 4) : 0);
            first = Math.Min(first, t.Begin + lower * t.Duration);
            last = Math.Max(last, t.Begin + Math.Min(upper, Math.Min(1, t.Repeat)) * t.Duration);
        }
        bool editable = t.Shape is null && t.Mode != "paced";
        bool integer = t.Color || t.Attribute == "visibility";
        double min = double.NegativeInfinity, max = double.PositiveInfinity;
        if (t.Color) { min = 0; max = 255; }
        else if (t.Attribute == "visibility") { min = 0; max = 2; }
        else if (t.Motion is not null || t.Attribute is "opacity" or "fill-opacity" or "stroke-opacity" or "stop-opacity" or "offset")
        { min = 0; max = 1; }
        else if (t.Attribute is "r" or "rx" or "ry" or "width" or "height" or "stroke-width" or "stdDeviation") min = 0;
        return new(original, first, last, editable, min, max, integer);
    }

    internal static XyvTrack Preview(XyvTrack track, int component, int key, XyvCurvePoint original, XyvCurvePoint target)
    {
        var times = (double[])track.Times.Clone();
        var values = (double[][])track.Values.Clone();
        if (target.Seconds != original.Seconds) times[key] += (target.Seconds - original.Seconds) / track.Duration;
        if (target.Value != original.Value)
        { values[key] = (double[])values[key].Clone(); values[key][component] = target.Value; }
        return track with { Times = times, Values = values };
    }
}