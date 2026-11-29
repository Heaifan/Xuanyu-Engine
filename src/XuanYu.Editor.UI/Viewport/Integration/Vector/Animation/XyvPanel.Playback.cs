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
        _animationTracks.Bind(_playback);
        ShowAnimationChannel(null);
        ClearKeyInspector();
        _animationIssues.ItemsSource = _playback.Diagnostics;
        _animationSummary.Text = $"可求值 {_playback.TrackCount}/{_document.Animations.Count} · 未支持 {_playback.Diagnostics.Count} 项";
        if (reset) _animationLoop.IsChecked = _playback.HasIndefinite;
        SeekAnimation(reset ? 0 : Math.Min(_animationPosition, _playback.Duration));
        if (reset) Dispatcher.UIThread.Post(() => { if (_animationMode) _canvas.FitAnimationPage(); }, DispatcherPriority.Loaded);
    }

    private void ExitAnimation()
    {
        PauseAnimation(); _playback = null;
        _canvas.SetDocument(_document.ViewBox, _document.Visual as XyvNativeScene, false);
    }

    private void StartAnimation()
    {
        if (SourceDirty || _playback is not { TrackCount: > 0 } playback || _animationTimer.IsEnabled) return;
        if (_animationPosition >= playback.Duration && !SeekAnimation(0)) return;
        _animationClock.Restart(); _animationTimer.Start();
    }

    private void PauseAnimation() { _animationTimer.Stop(); _animationClock.Reset(); }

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
        SeekAnimation(next);
    }

    private bool SeekAnimation(double seconds)
    {
        if (_playback is not { } playback) return false;
        seconds = Math.Clamp(seconds, 0, playback.Duration);
        try
        {
            if (playback.TrackCount > 0)
                _canvas.SetDocument(_document.ViewBox, (XyvNativeScene)playback.EvaluateVisual(seconds), false);
            _animationPosition = seconds;
            _animationTracks.SetPosition(seconds);
            _animationTime.Text = $"{seconds:0.000} / {playback.Duration:0.000} s";
            if (!SourceDirty) _status.Text = $"XYV · 动画预览 · {seconds:0.000}s · 可求值 {playback.TrackCount} · 未支持 {playback.Diagnostics.Count}";
            return true;
        }
        catch (Exception error)
        {
            PauseAnimation(); _status.Text = $"XYV 动画求值失败：{error.Message}";
            return false;
        }
    }
}