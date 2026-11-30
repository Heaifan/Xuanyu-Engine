namespace XuanYu.Editor.Xyv;

public readonly record struct XyvCurvePoint(double Seconds, double Value);

public sealed record XyvCurveSeries(string Name, IReadOnlyList<XyvCurvePoint> Points,
    IReadOnlyList<XyvCurvePoint> Keys);

internal static class XyvAnimationCurve
{
    internal static IReadOnlyList<XyvCurveSeries> Build(XyvTrack track)
    {
        var names = Names(track);
        return Array.AsReadOnly(names.Select((name, i) => BuildSeries(track, name, i)).ToArray());
    }

    private static XyvCurveSeries BuildSeries(XyvTrack t, string name, int component)
    {
        double limit = Math.Min(1, t.Repeat);
        double Value(int key) => t.Shape is null ? t.Values[key][component] : key / (double)(t.Times.Length - 1);
        XyvCurvePoint Point(double progress, double value) => new(t.Begin + progress * t.Duration, value);
        List<XyvCurvePoint> points = [Point(0, Value(0))];
        List<XyvCurvePoint> keys = [points[0]];
        for (int i = 0; i < t.Times.Length - 1 && t.Times[i] < limit; i++)
        {
            double start = t.Times[i], end = Math.Min(limit, t.Times[i + 1]);
            int steps = t.Mode == "spline" ? 64 : 1;
            for (int j = 1; j <= steps; j++)
            {
                double p = j == steps ? end : start + (end - start) * j / steps;
                double w = t.SegmentWeight(i, p);
                points.Add(Point(p, Value(i) * (1 - w) + Value(i + 1) * w));
            }
            if (end == t.Times[i + 1])
            {
                var key = Point(end, Value(i + 1)); keys.Add(key);
                if (t.Mode == "discrete") points.Add(key);
            }
        }
        if (limit > t.Times[^1]) points.Add(Point(limit, Value(t.Times.Length - 1)));
        return new(name, points.AsReadOnly(), keys.AsReadOnly());
    }

    private static string[] Names(XyvTrack t)
    {
        if (t.Shape is not null) return ["形变进度"];
        if (t.Motion is not null) return ["路径进度"];
        if (t.Color) return ["R", "G", "B"];
        return t.Transform switch
        {
            "rotate" => t.Values[0].Length == 1 ? ["角度 (°)"] : ["角度 (°)", "中心 X", "中心 Y"],
            "translate" or "scale" => t.Values[0].Length == 1 ? ["X"] : ["X", "Y"],
            _ => [t.Attribute == "visibility" ? "0=visible / 1=hidden / 2=collapse" : t.Attribute]
        };
    }
}