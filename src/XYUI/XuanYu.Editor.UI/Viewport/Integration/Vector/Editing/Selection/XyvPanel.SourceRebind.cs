using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void CommitSourcePreview(XyvDocument preview, string text)
    {
        var layer = _layers.SelectedId;
        bool fit = !_document.HasDrawable || _document.ViewBox != preview.ViewBox;
        var old = _document.Animations.Select(HistoryIdentity).ToArray();
        bool same = old.SequenceEqual(preview.Animations.Select(HistoryIdentity));
        var sources = _animationMode ? _animationTracks.SelectedSources : [];
        int primary = _animationMode ? _animationTracks.SelectedChannel?.SourceIndex ?? -1 : -1;
        var keys = _animationTracks.Selection;
        var counts = _playback?.Channels.ToDictionary(c => c.SourceIndex, c => c.KeySeconds.Count);
        int segment = _splineSegment, splineSource = _splineSource;
        bool changed;
        try { changed = _document.ApplyPreview(preview); }
        catch (InvalidOperationException error) { _sourceError = error.Message; UpdateSourceState(); return; }
        _sourceError = null; _committedSource = text;
        UpdateSourceState(); RefreshSourceBrowser();
        if (!changed) { if (_animationMode && _editingSource) PickSourceCaret(); return; }
        _committingSource = true;
        try
        {
            ShowDocument(_document, _document.IndexOf(layer));
            if (fit) _canvas.FitAll();
            if (!_animationMode) return;
            int caret = _sourceOpen && _editingSource ? AnimationSourceIndex().AtOffset(_source.CaretOffset) : -1;
            void Rebind()
            {
                EnterAnimation(false);
                if (same && sources.Length > 0 && counts is not null && (caret < 0 || caret == primary))
                {
                    var validKeys = _playback!.Channels.Where(c => keys.ContainsKey(c.SourceIndex) &&
                        counts.GetValueOrDefault(c.SourceIndex, -1) == c.KeySeconds.Count)
                        .ToDictionary(c => c.SourceIndex, c => keys[c.SourceIndex]);
                    _splineSource = splineSource; _splineSegment = segment; _retainSplineSegment = true;
                    try { _animationTracks.RestoreHistorySelection(primary, sources, validKeys); }
                    finally { _retainSplineSegment = false; }
                }
                else if (caret >= 0) PickSourceChannel(caret);
            }
            if (_curveMode && same && sources.Length > 0 && (caret < 0 || caret == primary)) _curveView.KeepView(Rebind);
            else Rebind();
        }
        finally { _committingSource = false; }
    }
}