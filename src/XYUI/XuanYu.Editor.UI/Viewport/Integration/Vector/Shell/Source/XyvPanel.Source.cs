using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly TextBox _source = new()
    {
        AcceptsReturn = true, FontFamily = EditorFontStyles.Code,
        FontSize = EditorFontStyles.CodeBody, TextWrapping = TextWrapping.Wrap,
        Background = EditorTheme.PanelBg, Foreground = EditorTheme.TextMain,
        BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1),
        Padding = new Thickness(8, 5), MinHeight = 0, MinWidth = 0
    };
    private readonly TextBlock _sourceFeedback = Hint("");
    private readonly TextBlock _sourcePosition = Hint("行 1 · 列 1 · SVG");
    private readonly Button _applySource = new() { Content = "保存 (Ctrl+S)" };
    private readonly Button _discardSource = new() { Content = "放弃修改" };
    private string _committedSource = "";
    private bool _animationMode;
    private bool SourceDirty => !string.Equals(_source.Text ?? "", _committedSource, StringComparison.Ordinal);

    private void UpdateSourcePosition()
    {
        string text = _source.Text ?? "";
        int caret = Math.Clamp(_source.CaretIndex, 0, text.Length);
        int line = 1, column = 1;
        for (int i = 0; i < caret; i++)
            if (text[i] == '\n') { line++; column = 1; } else column++;
        _sourcePosition.Text = $"行 {line} · 列 {column} · SVG";
    }

    private void SyncSource()
    {
        _sourceTimer.Stop();
        _sourceError = null;
        _committedSource = _document.FormattedSource;
        if (_source.Text != _committedSource) _source.Text = _committedSource;
        _committedSource = _source.Text ?? "";
        _sourceTimer.Stop();
        UpdateSourceState(); RefreshSourceBrowser();
    }

    private void UpdateSourceState()
    {
        bool dirty = SourceDirty;
        _sourceToggle.Content = dirty ? "SVG 源码 *" : "SVG 源码";
        _applySource.IsEnabled = true;
        _discardSource.IsEnabled = dirty;
        _undo.IsEnabled = dirty || _document.CanUndo;
        _redo.IsEnabled = !dirty && _document.CanRedo;
        HistoryChanged?.Invoke();
        _sourceFeedback.Foreground = _sourceError is null ? EditorTheme.TextSub : Brushes.IndianRed;
        _sourceFeedback.Text = !dirty ? "已保存到当前页面（未写入磁盘）。" : _sourceError is { } error
            ? $"SVG 无效：{error} · 保留上次有效画面；放弃修改后可继续编辑。" : "正在解析 SVG，稍后自动保存…";
        var animations = _document.Animations;
        string animationStatus = animations.Count == 0 ? "" :
            $" · SMIL {animations.Count} 项 · 目标未解析 {animations.Count(a => !a.HasTarget)} 项";
        _status.Text = dirty ? $"XYV · {_sourceFeedback.Text}"
            : _animationMode ? $"XYV · 动画编辑{animationStatus}" : $"XYV · 图层 {_document.Layers.Count} · Avalonia 矢量绘制{animationStatus}" + (animations.Count == 0 ? "" : " · 静态基准预览，尚未播放");
    }

    private void ApplySource() => Run(() =>
    {
        PrepareSourceEdit();
        int caret=_source.CaretIndex;
        if(!_animationMode && _committedSource!=_document.FormattedSource) { SyncSource(); _source.CaretIndex=Math.Min(caret,(_source.Text??"").Length); }
        if (!_animationMode) _canvas.FitAll();
        _sourceFeedback.Text = "已保存到当前页面（未写入磁盘）。";
    });

    private async Task CopySourceAsync()
    {
        try
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is null) return;
            await clipboard.SetTextAsync(_source.Text ?? "");
            _status.Text = SourceDirty ? "XYV · 已复制未应用的源码草稿。" : "XYV · 已复制 SVG 源码。";
        }
        catch (Exception error) { _status.Text = $"XYV 复制失败：{error.Message}"; }
    }
}