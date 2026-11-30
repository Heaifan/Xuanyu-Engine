using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvPlayback
{
    private readonly XElement _root;
    private readonly Func<XElement, IXyvVisual>? _compiler;
    private readonly Dictionary<int, XyvTrack> _tracks = [];
    private readonly XyvTimingPlan _timing;
    public IReadOnlyList<string> Diagnostics { get; }
    public IReadOnlyList<XyvTimelineChannel> Channels { get; }
    public int TrackCount => _tracks.Count;
    public double Duration => _timing.Duration;
    public bool HasIndefinite => _timing.HasCycle || _tracks.Values.Any(t => double.IsPositiveInfinity(t.Repeat));

    internal XyvPlayback(XElement root, IReadOnlyList<XyvAnimationInfo> animations, Func<XElement, IXyvVisual>? compiler)
    {
        _root = new(root); _compiler = compiler;
        var nodes = _root.DescendantsAndSelf().ToArray();
        Dictionary<int, XyvTimingRule> rules = []; List<string> errors = [];
        for (int i = 0; i < animations.Count; i++)
        {
            var info = animations[i];
            try
            {
                if (info.TargetPath is not { } path) throw new InvalidDataException("目标未解析。");
                var target = _root;
                foreach (string part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
                    target = target.Elements().ElementAt(int.Parse(part, System.Globalization.CultureInfo.InvariantCulture));
                if (XyvSvgAnimationReader.IsAnimation(target)) throw new InvalidDataException("暂不支持动画声明作为目标。");
                var rule = XyvTimingRule.Read(info.Begin);
                var track = XyvTrackReader.Read(info, target, Array.IndexOf(nodes, target), 0);
                _tracks.Add(i, track); rules.Add(i, rule);
            }
            catch (InvalidDataException error) { errors.Add($"轨道 {i + 1} · {info.Kind}/{info.AttributeName}：{error.Message}"); }
        }
        _timing = XyvTimingResolve.Compile(_tracks, rules, animations, errors);
        Channels = Array.AsReadOnly(_tracks.OrderBy(p => p.Key).Select(p => Channel(p.Key, p.Value, animations[p.Key])).ToArray());
        Diagnostics = errors.AsReadOnly();
    }
    private static XyvTimelineChannel Channel(int source, XyvTrack track, XyvAnimationInfo info)
    {
        var times = track.Times.Select(t => track.Begin + t * track.Duration).Where(t => t <= track.PreviewEnd).ToArray();
        return new(source, info.TargetId ?? info.TargetPath!, track.Attribute,
            track.Begin, track.PreviewEnd, track.Begin + track.Duration,
            Array.AsReadOnly(times), Array.AsReadOnly(track.Values.Take(times.Length).Select(track.Format).ToArray()), track.Mode);
    }
    internal XyvTrack Track(int source) => _tracks.TryGetValue(source, out var track) ? track :
        throw new InvalidDataException("该动画当前不可求值，不能编辑关键帧。");
    public IReadOnlyList<XyvCurveSeries> GetCurves(int source) => XyvAnimationCurve.Build(Track(source));
    public XyvCurveKeyLimits GetCurveKeyLimits(int source, int component, int key) => XyvCurveKeyEdit.Limits(Track(source), component, key);
    public IReadOnlyList<XyvCurveSeries> PreviewCurveKey(int source, int component, int key, XyvCurveKeyLimits limits, XyvCurvePoint target) =>
        XyvAnimationCurve.Build(XyvCurveKeyEdit.Preview(Track(source), component, key, limits.Original, target));
    public string? SampleChannel(int source, double seconds)
    {
        var track = Track(source);
        return _timing.Start(source, _timing.At(seconds)) is { } begin ? track.Sample(seconds, begin) : null;
    }
    public string EvaluateSvg(double seconds) => Frame(seconds).ToString();
    public IXyvVisual EvaluateVisual(double seconds) =>
        (_compiler ?? throw new InvalidOperationException("该文档没有 CAA 编译器。"))(Frame(seconds));

    private XElement Frame(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        var frame = new XElement(_root);
        var nodes = frame.DescendantsAndSelf().ToArray(); var starts = _timing.At(seconds);
        var active = _tracks.Select(p => (Source: p.Key, Track: p.Value, Begin: _timing.Start(p.Key, starts)))
            .Where(p => p.Begin.HasValue).OrderBy(p => p.Begin).ThenBy(p => p.Source)
            .Select(p => (p.Track, Value: p.Track.Sample(seconds, p.Begin!.Value))).Where(p => p.Value is not null).ToArray();
        foreach (var item in active)
            if (item.Track.Motion is null) nodes[item.Track.Target].SetAttributeValue(item.Track.Attribute, item.Value);
        // 路径运动作为独立补充变换，在普通 transform 动画之后合成。
        foreach (var group in active.Where(p => p.Track.Motion is not null).GroupBy(p => p.Track.Target))
        {
            var item = group.Last(); var node = nodes[group.Key];
            string basis = (string?)node.Attribute("transform") ?? "";
            string motion = item.Track.Motion!.Transform(XyvTrackValues.Number(item.Value!));
            node.SetAttributeValue("transform", (basis + " " + motion).Trim());
        }
        frame.Descendants().Where(XyvSvgAnimationReader.IsAnimation).Remove();
        return frame;
    }
}