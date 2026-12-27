using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void StepPlayhead(int direction, bool fine)
    {
        if (_playback is not { } playback) return;
        PauseAnimation();
        double seconds = XyvTimeInput.Step(_animationPosition, direction, fine, playback.Duration);
        if (SeekAnimation(seconds)) { _animationTracks.RevealTime(seconds); _curveView.RevealTime(seconds); }
    }
    private void ConfigureTimeInput()
    {
        StyleButton(_animationTime);
        _animationTime.MinWidth = 88; _animationTime.Height = EditorTimelineChrome.ButtonSize;
        _animationTime.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        ToolTip.SetTip(_animationTime, "输入秒数跳转 (Enter 确认 / Esc 取消)");
        _animationTime.Click += (_, _) => Run(OpenTimeInput);
    }
    private void OpenTimeInput()
    {
        if (_playback is not { } playback) return;
        PauseAnimation();
        var input = new TextBox { Text = _animationPosition.ToString("0.###", CultureInfo.InvariantCulture), Width = 112 };
        var go = new Button { Content = "跳转" }; StyleButton(go);
        var message = Hint("输入秒数，例如 1.2");
        var flyout = new CenteredEditorDialog { Title = "定位播放时间", Content = new StackPanel { Spacing = EditorSpacing.Xs, Children = { message, input, go } } };
        void Apply()
        {
            if (!XyvTimeInput.TryParse(input.Text, playback.Duration, out double seconds))
            { message.Text = "请输入有效秒数（小数点 .）"; return; }
            if (!SeekAnimation(seconds)) return;
            _animationTracks.RevealTime(seconds); _curveView.RevealTime(seconds);
            flyout.Hide();
        }
        go.Click += (_, _) => Run(Apply);
        input.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; Run(Apply); }
            else if (e.Key == Key.Escape) { e.Handled = true; flyout.Hide(); }
        };
        flyout.ShowAt(_animationTime);
    }

    private Panel BuildAnimationTransport()
    {
        SetTransportIcon(_animationPlay, EditorTimelineChrome.PlayGlyph, "播放");
        SetTransportIcon(_animationPause, EditorTimelineChrome.PauseGlyph, "暂停");
        SetTransportIcon(_animationStop, EditorTimelineChrome.StopGlyph, "停止并回到起点");
        _animationPlay.Click += (_, _) => StartAnimation();
        _animationPause.Click += (_, _) => PauseAnimation();
        _animationStop.Click += (_, _) => SeekAnimationBoundary(false);
        var bar = EditorTimelineChrome.Commands();
        bar.Children.Add(KeyTool(EditorTimelineChrome.FirstGlyph, "跳到起点", () => SeekAnimationBoundary(false)));
        bar.Children.Add(KeyTool(EditorTimelineChrome.PreviousKeyGlyph, "上一个关键帧", () => JumpKey(false)));
        bar.Children.Add(KeyTool(EditorTimelineChrome.PreviousStepGlyph, "向前步进（左方向键）", () => StepPlayhead(-1, false)));
        bar.Children.Add(EditorTimelineChrome.TransportSlot(_animationPlay, _animationPause));
        bar.Children.Add(KeyTool(EditorTimelineChrome.NextStepGlyph, "向后步进（右方向键）", () => StepPlayhead(1, false)));
        bar.Children.Add(KeyTool(EditorTimelineChrome.NextKeyGlyph, "下一个关键帧", () => JumpKey(true)));
        bar.Children.Add(KeyTool(EditorTimelineChrome.LastGlyph, "跳到终点", () => SeekAnimationBoundary(true)));
        bar.Children.Add(_animationStop);
        RefreshAnimationTransport();
        return bar;
    }

    private void SeekAnimationBoundary(bool end)
    {
        PauseAnimation();
        if (_playback is not { } playback) return;
        double seconds = end ? playback.Duration : 0;
        if (SeekAnimation(seconds)) { _animationTracks.RevealTime(seconds); _curveView.RevealTime(seconds); }
    }

    private void RefreshAnimationTransport()
    {
        _animationPlay.IsVisible = !_animationTimer.IsEnabled;
        _animationPause.IsVisible = _animationTimer.IsEnabled;
        TopToolRow.Paint(_animationPause, _animationTimer.IsEnabled);
    }
}