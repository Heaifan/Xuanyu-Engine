using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private string? _indexedAnimationSource;
    private XyvSourceAnimationIndex? _sourceAnimationIndex;
    private bool _selectingFromSource;
    private XyvSourceAnimationIndex AnimationSourceIndex()
    {
        if (_sourceAnimationIndex is null || _indexedAnimationSource != _committedSource)
        {
            _sourceAnimationIndex = new(_committedSource);
            _indexedAnimationSource = _committedSource;
        }
        return _sourceAnimationIndex;
    }
    private void WireAnimationSourceSelection()
    {
        _source.AddHandler(PointerReleasedEvent, (_, _) => Run(PickSourceCaret),
            Avalonia.Interactivity.RoutingStrategies.Bubble, true);
        _source.AddHandler(KeyUpEvent, (_, e) =>
        {
            if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End or Key.PageUp or Key.PageDown)
                Run(PickSourceCaret);
        }, Avalonia.Interactivity.RoutingStrategies.Bubble, true);
    }
    private void PickSourceCaret()
    {
        if (!_animationMode || !_sourceOpen || SourceDirty || _committingSource) return;
        PickSourceChannel(AnimationSourceIndex().AtOffset(_source.CaretOffset));
    }
    private void PickSourceLine(int line)
    {
        if (!_animationMode || SourceDirty) return;
        PickSourceChannel(AnimationSourceIndex().AtLine(line));
    }
    private void PickSourceChannel(int source)
    {
        if (source < 0 || _playback is not { } playback) return;
        if (!playback.Channels.Any(c => c.SourceIndex == source))
        {
            _status.Text = $"XYV · 动画声明 {source + 1} 当前不可求值，请查看解析诊断。";
            return;
        }
        if (_animationTracks.SelectedSources.SequenceEqual(new[] { source })) return;
        _selectingFromSource = true;
        try
        {
            if (!string.IsNullOrWhiteSpace(_channelSearch.Text)) _channelSearch.Text = "";
            _animationTracks.SelectSources([source]);
        }
        finally { _selectingFromSource = false; }
    }
    private void NavigateAnimationSource(int source)
    {
        if (SourceDirty || !_sourceOpen || _selectingFromSource || _committingSource) return;
        var span = AnimationSourceIndex().Spans[source];
        if (!_editingSource) { HighlightSource(span.Line - 1); return; }
        _source.CaretOffset = span.Start;
        _source.Select(span.Start, span.End - span.Start); _source.ScrollToLine(span.Line);
        _sourcePosition.Text = $"行 {span.Line} · 动画声明 · SVG";
    }
}