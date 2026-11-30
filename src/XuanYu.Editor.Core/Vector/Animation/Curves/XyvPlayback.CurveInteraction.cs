namespace XuanYu.Editor.Xyv;

public sealed partial class XyvPlayback
{
    public (string Mode, IReadOnlyList<double> Times, IReadOnlyList<XyvDocument.Spline> Splines)
        GetAnimationInterpolation(int source)
    {
        var track = Track(source);
        return (track.Mode, Array.AsReadOnly(track.Times),
            Array.AsReadOnly(track.Splines.Select(XyvDocument.Spline.Read).ToArray()));
    }

    public IReadOnlyList<XyvCurveSeries> PreviewCurveSpline(int source, int segment, XyvDocument.Spline spline)
    {
        var track = Track(source);
        if (track.Mode != "spline" || segment < 0 || segment >= track.Splines.Length ||
            spline.Values.Any(v => !double.IsFinite(v) || v < 0 || v > 1))
            throw new InvalidDataException("无效贝塞尔预览参数。");
        var splines = (double[][])track.Splines.Clone();
        splines[segment] = spline.Values;
        return XyvAnimationCurve.Build(track with { Splines = splines });
    }

    public (double First, double Last) GetCurveMoveRange(IReadOnlyDictionary<int, int[]> selection)
    {
        double first = double.NegativeInfinity, last = double.PositiveInfinity;
        foreach (var pair in selection)
        {
            var track = Track(pair.Key); var keys = pair.Value.ToHashSet();
            foreach (int key in keys)
            {
                if (track.Mode == "paced" || key == 0 || key == track.Times.Length - 1 && track.Mode != "discrete")
                    return (0, 0);
                double t = track.Times[key], prior = track.Times[key - 1];
                if (!keys.Contains(key - 1))
                    first = Math.Max(first, (prior + Math.Min(1e-6, (t - prior) / 4) - t) * track.Duration);
                double limit = Math.Min(1, track.Repeat);
                last = Math.Min(last, (limit - t) * track.Duration);
                if (key + 1 < track.Times.Length && !keys.Contains(key + 1))
                {
                    double next = track.Times[key + 1];
                    last = Math.Min(last, (next - Math.Min(1e-6, (next - t) / 4) - t) * track.Duration);
                }
            }
        }
        return selection.Count == 0 ? (0, 0) : (Math.Min(0, first), Math.Max(0, last));
    }

    public IReadOnlyDictionary<int, IReadOnlyList<XyvCurveSeries>> PreviewCurveMove(
        IReadOnlyDictionary<int, int[]> selection, double seconds)
    {
        var range = GetCurveMoveRange(selection);
        if (!double.IsFinite(seconds) || seconds < range.First || seconds > range.Last)
            throw new InvalidDataException("批量关键帧移动超出共同区间。");
        return selection.ToDictionary(p => p.Key, p =>
        {
            var track = Track(p.Key); var times = (double[])track.Times.Clone();
            foreach (int key in p.Value.Distinct()) times[key] += seconds / track.Duration;
            return XyvAnimationCurve.Build(track with { Times = times });
        });
    }
}