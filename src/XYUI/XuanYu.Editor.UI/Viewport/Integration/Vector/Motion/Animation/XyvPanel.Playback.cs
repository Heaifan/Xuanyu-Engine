using System.Diagnostics;
using Avalonia.Threading;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly DispatcherTimer _animationTimer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Stopwatch _animationClock = new();
    private XyvPlayback? _playback;
    private double _animationPosition;

    private void EnterAnimation(bool reset = true)
    {
        PauseAnimation(); _playback = _document.CreatePlayback();
        _animationRange.Text = FormattableString.Invariant($"范围 0.000–{_playback.Duration:0.000} s");
        _animationTracks.Bind(_playback, _document, reset);
        BindCurveChannels(_playback);
        ShowAnimationChannel(null);
        ClearKeyInspector();
        UpdateAnimationProblems();
        if (reset) _animationLoop.IsChecked = _playback.HasIndefinite;
        SeekAnimation(reset ? 0 : Math.Min(_animationPosition, _playback.Duration));
        SyncChannelsFromLayers();
        if (reset) Dispatcher.UIThread.Post(() => { if (_animationMode) _canvas.FitAnimationPage(); }, DispatcherPriority.Loaded);
    }
    private void ExitAnimation()
    {
        PauseAnimation(); _playback = null; _problemButton.IsVisible = false;
        BindCurveChannels(null); _canvas.SetLayerFocus([]);
        _canvas.SetDocument(_document.ViewBox, _document.Visual as XyvNativeScene, false);
    }
    private void StartAnimation()
    {
        if (SourceDirty || _playback is not { TrackCount: > 0 } playback || _animationTimer.IsEnabled) return;
        if (_animationPosition >= playback.Duration && !SeekAnimation(0)) return;
        FollowAnimationPlayback();
        _animationClock.Restart(); _animationTimer.Start(); RefreshAnimationTransport(); UpdateAnimationProperties();
    }
    private void PauseAnimation()
    {
        _animationTimer.Stop(); _animationClock.Reset(); RefreshAnimationTransport();
        if (_playback is not null) UpdateAnimationProperties();
    }
    private void AdvanceAnimation()
    {
        if (!_animationMode || _playback is not { } playback) { PauseAnimation(); return; }
        double speed = _animationSpeed.SelectedIndex switch { 0 => .25, 1 => .5, 3 => 2, 4 => 4, _ => 1 };
        double next = _animationPosition + _animationClock.Elapsed.TotalSeconds * speed;
        _animationClock.Restart();
        if (next >= playback.Duration)
        {
            if (_animationLoop.IsChecked == true) next %= playback.Duration;
            else { next = playback.Duration; PauseAnimation(); }
        }
        if (SeekAnimation(next)) FollowAnimationPlayback();
    }
    private void FollowAnimationPlayback()
    {
        _animationTracks.FollowPlayback(_animationPosition);
        if (_curveMode) _curveView.FollowPlayback(_animationPosition);
    }
    private bool SeekAnimation(double seconds)
    {
        if (_playback is not { } playback) return false;
        seconds = Math.Clamp(seconds, 0, playback.Duration);
        try
        {
            if (playback.TrackCount > 0)
                _canvas.SetDocument(_document.ViewBox, (XyvNativeScene)playback.EvaluateVisual(seconds), false, animationFrame: true);
            _animationPosition = seconds;
            _animationTracks.SetPosition(seconds);
            _curveView.SetPosition(seconds);
            UpdateAnimationProperties();
            _animationTime.Content = FormattableString.Invariant($"{seconds:0.000} s");
            if (!SourceDirty) _status.Text = $"XYV · 动画预览 · {seconds:0.000}s · 可求值 {playback.TrackCount}/{_document.Animations.Count}";
            return true;
        }
        catch (Exception error)
        {
            PauseAnimation(); _status.Text = $"XYV 动画求值失败：{error.Message}";
            return false;
        }
    }
}