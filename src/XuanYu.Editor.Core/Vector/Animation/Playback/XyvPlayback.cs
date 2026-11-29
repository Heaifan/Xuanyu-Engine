using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed class XyvPlayback
{
    private readonly XElement _root;
    private readonly Func<XElement, IXyvVisual>? _compiler;
    private readonly XyvTrack[] _tracks;
    public IReadOnlyList<string> Diagnostics { get; }
    public IReadOnlyList<XyvTimelineChannel> Channels { get; }
    public int TrackCount => _tracks.Length;
    public double Duration { get; }
    public bool HasIndefinite => _tracks.Any(t => double.IsPositiveInfinity(t.Repeat));

    internal XyvPlayback(XElement root, IReadOnlyList<XyvAnimationInfo> animations, Func<XElement, IXyvVisual>? compiler)
    {
        _root = new(root); _compiler = compiler;
        var nodes = _root.DescendantsAndSelf().ToArray();
        var tracks = new List<XyvTrack>(); var errors = new List<string>();
        var channels = new List<XyvTimelineChannel>();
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
                var track = XyvTrackReader.Read(info, target, Array.IndexOf(nodes, target));
                tracks.Add(track);
                var times = track.Times.Select(t => track.Begin + t * track.Duration).Where(t => t <= track.PreviewEnd).ToArray();
                channels.Add(new(i, info.TargetId ?? path, track.Attribute,
                    track.Begin, track.PreviewEnd, track.Begin + track.Duration,
                    Array.AsReadOnly(times), Array.AsReadOnly(track.Values.Take(times.Length).Select(track.Format).ToArray()), track.Mode));
            }
            catch (InvalidDataException error) { errors.Add($"轨道 {i + 1} · {info.Kind}/{info.AttributeName}：{error.Message}"); }
        }
        _tracks = tracks.OrderBy(t => t.Begin).ToArray();
        Channels = channels.AsReadOnly();
        Diagnostics = errors.AsReadOnly();
        Duration = _tracks.Length == 0 ? 0 : _tracks.Max(t => t.PreviewEnd);
    }

    public string EvaluateSvg(double seconds) => Frame(seconds).ToString();
    public IXyvVisual EvaluateVisual(double seconds) =>
        (_compiler ?? throw new InvalidOperationException("该文档没有 CAA 编译器。"))(Frame(seconds));

    private XElement Frame(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        var frame = new XElement(_root);
        var nodes = frame.DescendantsAndSelf().ToArray();
        foreach (var track in _tracks)
            if (track.Sample(seconds) is { } value) nodes[track.Target].SetAttributeValue(track.Attribute, value);
        frame.Descendants().Where(XyvSvgAnimationReader.IsAnimation).Remove();
        return frame;
    }
}