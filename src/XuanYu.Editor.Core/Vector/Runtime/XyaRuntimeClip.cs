using System.Xml.Linq;
using XuanYu.Render;

namespace XuanYu.Editor.Xyv;

public sealed class XyaRuntimeClip
{
    private readonly XyvPlayback _playback;
    private readonly SvgContentFit _fit;
    private readonly string _id;
    private readonly Dictionary<double, RenderMesh?> _frames = [];
    public double Duration => _playback.Duration;
    public bool HasIndefinite => _playback.HasIndefinite;
    public int TrackCount => _playback.TrackCount;
    public IReadOnlyList<string> Diagnostics => _playback.Diagnostics;
    public long FrameBuildCount { get; private set; }
    public int CachedFrameCount => _frames.Count;

    public XyaRuntimeClip(string id, XElement resolved)
    {
        _id = id;
        _playback = new XyvPlayback(resolved, XyvSvgAnimationReader.Read(resolved), null);
        var basis = XyvDocument.MaterializeInstanceClips(XyvSvgAnimationReader.BaseFrame(resolved));
        var mesh = SvgMeshReader.ReadDocument(id, basis, out _)
            ?? throw new InvalidDataException("动画资产缺少可绘制的基础帧。");
        _fit = SvgMeshFit.Measure(mesh);
    }

    public RenderMesh? Sample(double seconds, bool loop)
    {
        if (!double.IsFinite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        double time = seconds;
        if (!HasIndefinite && Duration > 0 && loop) time %= Duration;
        double key = Math.Floor(time * 30) / 30;
        if (!HasIndefinite && Duration > 0 && time >= Duration)
            key = Duration;
        if (_frames.TryGetValue(key, out var cached)) return cached;
        var frame = XyvDocument.MaterializeInstanceClips(XElement.Parse(_playback.EvaluateSvg(key)));
        var mesh = SvgMeshReader.ReadDocument(_id, frame, out _);
        if (mesh is not null) mesh = SvgMeshFit.Apply(mesh, _fit);
        // 保留有限数量的姿态，避免长循环动画使 CPU 缓存无限增长。
        if (_frames.Count >= 120) _frames.Remove(_frames.Keys.First());
        _frames.Add(key, mesh);
        FrameBuildCount++;
        return mesh;
    }
}