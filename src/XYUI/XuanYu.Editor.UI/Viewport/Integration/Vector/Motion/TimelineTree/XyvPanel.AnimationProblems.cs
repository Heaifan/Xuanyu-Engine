using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Button _problemButton = new() { IsVisible = false };
    private Control BuildStatusBar()
    {
        var row = new Grid { ColumnDefinitions = new("*,Auto"), Background = EditorTheme.PanelHeaderBg };
        _status.Margin = new Thickness(EditorSpacing.Md, 0); _status.TextTrimming = TextTrimming.CharacterEllipsis;
        StyleButton(_problemButton); _problemButton.Height = 22; _problemButton.MinHeight = 0;
        _problemButton.Padding = new Thickness(EditorSpacing.Md, 0); _problemButton.VerticalAlignment = VerticalAlignment.Center;
        ToolTip.SetTip(_problemButton, "打开 SVG 动画解析问题");
        var dialog = new CenteredEditorDialog { Title = "SVG 动画解析问题", Content = new StackPanel { Width = 340, Spacing = EditorSpacing.Sm,
            Children = { _animationSummary, new ScrollViewer { MaxHeight = 250, Content = _animationIssues } } } };
        _problemButton.Click += (_, _) => Run(() => dialog.ShowAt(_problemButton));
        Place(row, _status, 0); Place(row, _problemButton, 0, 1); return row;
    }
    private void UpdateAnimationProblems()
    {
        var playback = _playback!;
        _animationSummary.Text = $"可求值 {playback.TrackCount}/{_document.Animations.Count} · 未支持 {playback.Diagnostics.Count} 项";
        _animationIssues.Text = playback.Diagnostics.Count == 0 ? "没有发现不支持的动画声明。" : string.Join("\n\n", playback.Diagnostics);
        _problemButton.Content = $"问题 {playback.Diagnostics.Count}";
        _problemButton.IsVisible = true;
    }
}