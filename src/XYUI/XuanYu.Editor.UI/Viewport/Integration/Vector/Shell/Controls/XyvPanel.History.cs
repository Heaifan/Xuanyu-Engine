namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    public event Action? HistoryChanged;
    public bool CanRunHistory(bool redo) => redo ? !SourceDirty && _document.CanRedo : SourceDirty || _document.CanUndo;

    public void RunHistory(bool redo) => Run(() =>
    {
        if (!CanRunHistory(redo)) return;
        if (_animationMode) PauseAnimation();
        _canvas.SetTool(XuanYu.Editor.Xyv.XyvTool.Select);
        if (SourceDirty) RefreshSourcePreview();
        if (!redo && SourceDirty && _sourceError is not null) { DiscardSource(); return; }
        PrepareSourceEdit();
        if (redo ? !_document.CanRedo : !_document.CanUndo) return;
        var layer = _layers.SelectedId;
        int[] sources = _animationMode ? _animationTracks.SelectedSources : [];
        int primary = _animationMode ? _animationTracks.SelectedChannel?.SourceIndex ?? -1 : -1;
        var keys = _animationTracks.Selection;
        var channels = _playback?.Channels;
        var identities = _document.Animations.Select(HistoryIdentity).ToArray();
        int segment = _splineSegment, splineSource = _splineSource;
        if (redo) _document.Redo(); else _document.Undo();
        bool sameTracks = identities.SequenceEqual(_document.Animations.Select(HistoryIdentity));
        void Rebind()
        {
            Refresh(_document.IndexOf(layer));
            if (!_animationMode) return;
            EnterAnimation(false);
            if (!sameTracks || sources.Length == 0 || channels is null) return;
            var oldCounts = channels.ToDictionary(c => c.SourceIndex, c => c.KeySeconds.Count);
            var validKeys = _playback!.Channels.Where(c => keys.ContainsKey(c.SourceIndex) &&
                oldCounts.GetValueOrDefault(c.SourceIndex, -1) == c.KeySeconds.Count)
                .ToDictionary(c => c.SourceIndex, c => keys[c.SourceIndex]);
            _splineSource = splineSource; _splineSegment = segment;
            _retainSplineSegment = true;
            try { _animationTracks.RestoreHistorySelection(primary, sources, validKeys); }
            finally { _retainSplineSegment = false; }
        }
        if (_curveMode && _animationMode && sameTracks && sources.Length > 0) _curveView.KeepView(Rebind);
        else Rebind();
    });

    private static (string Kind, Guid? Layer, string? Path, string? Attribute, string? Id, string? Type) HistoryIdentity(
        XuanYu.Editor.Xyv.XyvAnimationInfo info) =>
        (info.Kind, info.TargetLayerId, info.TargetPath, info.AttributeName,
            info.Attributes.GetValueOrDefault("id"), info.Attributes.GetValueOrDefault("type"));
}