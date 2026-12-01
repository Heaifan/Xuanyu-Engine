using System.Diagnostics;
using System.Xml.Linq;
using XuanYu.Editor.Xyv;
using XuanYu.Render;
using XuanYu.Runtime;

namespace XuanYu.Editor.Preview;

public readonly record struct SymbolAnimationSettings(double Speed, double Offset, bool Loop, bool Playing)
{
    public static SymbolAnimationSettings Default => new(1,0,true,true);
}

public sealed partial class PreviewScene
{
    private readonly Dictionary<string, XyaRuntimeClip?> _animationClips = [];
    private readonly Dictionary<Guid, (string Asset, SymbolAnimationSettings Settings, double Started)> _animationStates = [];
    private Dictionary<Guid, (string Asset, SymbolAnimationSettings Settings, double Started)>? _simulationAnimations;
    private readonly Stopwatch _animationClock = Stopwatch.StartNew();
    private double _animationTime;
    private bool _animationSimulation;

    private void RegisterAnimation(string id, XElement root)
    {
        var clip = new XyaRuntimeClip(id, root);
        foreach (string error in clip.Diagnostics) Console.WriteLine($"[XYA/动画] {id} {error}");
        _animationClips[id] = clip.TrackCount > 0 ? clip : null;
    }

    public SymbolAnimationSettings? GetSymbolAnimation(Guid id)
    {
        var mesh = _bridge.GetResource(id, EntityRepresentationKind.Symbol);
        if (mesh is null || !_animationClips.TryGetValue(mesh.AssetId,out var clip) || clip is null) return null;
        return _animationStates.TryGetValue(id,out var state) && state.Asset == mesh.AssetId
            ? state.Settings : SymbolAnimationSettings.Default;
    }

    public void SetSymbolAnimation(Guid id, SymbolAnimationSettings settings)
    {
        if (!double.IsFinite(settings.Speed) || settings.Speed <= 0 || !double.IsFinite(settings.Offset) || settings.Offset < 0)
            throw new ArgumentException("动画倍速必须为正数，时间偏移必须为非负数。");
        if (GetSymbolAnimation(id) is null) throw new InvalidOperationException("当前实体没有可播放动画。");
        var mesh = _bridge.GetResource(id, EntityRepresentationKind.Symbol)!;
        _animationStates[id] = (mesh.AssetId,settings,_animationClock.Elapsed.TotalSeconds);
        Publish();
    }

    public void SetSymbolAnimationPlaying(Guid id, bool playing, bool restart = false)
    {
        var settings = GetSymbolAnimation(id) ?? throw new InvalidOperationException("当前实体没有动画。");
        if (!restart && settings.Playing == playing) return;
        double position = settings.Offset;
        if (settings.Playing && _animationStates.TryGetValue(id,out var state))
            position += Math.Max(0,_animationClock.Elapsed.TotalSeconds-state.Started)*settings.Speed;
        SetSymbolAnimation(id,settings with { Playing = playing, Offset = restart ? 0 : position });
    }

    internal void PrepareSymbolFrames(WorldRenderBridge? runtime, double simulationTime)
    {
        _animationSimulation = runtime is not null;
        _animationTime = _animationSimulation ? simulationTime : _animationClock.Elapsed.TotalSeconds;
        if (_animationSimulation) _simulationAnimations ??= new(_animationStates);
        else _simulationAnimations = null;
        _bridge.SymbolFrame = ResolveSymbolFrame;
        if (runtime is not null) runtime.SymbolFrame = ResolveSymbolFrame;
    }

    private RenderMesh? ResolveSymbolFrame(Guid id, RenderMesh mesh)
    {
        if (!_animationClips.TryGetValue(mesh.AssetId,out var clip) || clip is null) return mesh;
        var states = _animationSimulation ? _simulationAnimations! : _animationStates;
        if (!states.TryGetValue(id,out var state) || state.Asset != mesh.AssetId)
        {
            state = (mesh.AssetId,SymbolAnimationSettings.Default,_animationSimulation ? 0 : _animationTime);
            states[id] = state;
        }
        var settings = state.Settings;
        double elapsed = _animationSimulation ? _animationTime : Math.Max(0,_animationTime-state.Started);
        try { return clip.Sample(settings.Offset+(settings.Playing ? elapsed*settings.Speed : 0),settings.Loop); }
        catch (Exception error) when (error is InvalidDataException or NotSupportedException or InvalidOperationException)
        {
            _animationClips[mesh.AssetId] = null;
            Console.WriteLine($"[XYA/动画] {mesh.AssetId} 回退基础帧：{error.Message}");
            return mesh;
        }
    }
}