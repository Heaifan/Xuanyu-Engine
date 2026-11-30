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
        var flyout = new Flyout { Content = new StackPanel { Spacing = 4, Children = { message, input, go } } };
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
        flyout.ShowAt(_animationTime); input.Focus(); input.SelectAll();
    }
}