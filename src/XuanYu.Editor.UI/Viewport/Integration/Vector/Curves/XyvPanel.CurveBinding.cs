using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void BindCurveChannels(XyvPlayback? playback)
    {
        _curveCache.Clear(); _curveSources = [];
        _curveView.Bind([], playback?.Duration ?? 0);
    }
    private void SyncCurveSelection(int source)
    {
        if (!_curveMode || _playback is not { } playback) return;
        var sources = _animationTracks.SelectedSources.Where(_animationTracks.SourceVisible).Order().ToArray();
        if (!_curveSources.SequenceEqual(sources))
        {
            _curveSources = sources;
            foreach (int i in sources)
                if (!_curveCache.ContainsKey(i)) _curveCache[i] = playback.GetCurves(i);
            _curveView.Bind(sources.SelectMany(i => _curveCache[i].Select((curve, component) =>
                new XyvDisplayedCurve(i, component, curve))).ToArray(), playback.Duration);
        }
        _curveView.SetSelected(_animationTracks.Selection.SelectMany(pair => pair.Value.Select(k =>
            (pair.Key, playback.Channels.First(c => c.SourceIndex == pair.Key).KeySeconds[k]))));
        _curveView.SetPosition(_animationPosition);
    }
}