using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using XuanYu.Editor.Source;

namespace XuanYu.Editor.UI;

internal sealed partial class XylCompositePanel
{
    private readonly TextBox _source = new() { AcceptsReturn = true, AcceptsTab = true, FontFamily = EditorFontStyles.Code, FontSize = EditorFontStyles.CodeBody };
    private readonly TextBlock _feedback = new() { FontFamily = EditorFontStyles.Ui, FontSize = EditorFontStyles.Caption },
        _position = new() { FontFamily = EditorFontStyles.Ui, FontSize = EditorFontStyles.Caption };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private string _snapshot = "";
    private bool _sync, _invalid, _revealing;
    private JsonSourceIndex? _index;
    private Control BuildSource() => new EditorJsonSourceView(_source, _feedback, _position, "复合模型 JSON",
        () => Run(() => { Flush(); RequireSource(); Refresh(true); }), () => Refresh(true), _status);
    private void WireSource() => EditorJsonSourceView.BindConfirmed(_source, _timer,
        () =>
        {
            if (_sync) return false;
            bool pending = (_source.Text ?? "") != _snapshot;
            _rows.IsEnabled = !pending;
            if (!pending && _invalid) Refresh(false);
            return pending;
        }, () => Run(Flush), SourcePosition);
    private void Flush()
    {
        _timer.Stop(); if (_sync) return;
        string source = _source.Text ?? "";
        if (source == _snapshot) { if (_invalid) Refresh(false); return; }
        try { _session.ApplySource(ResourcesOfModel, source); }
        catch (Exception error)
        { _invalid = true; Feedback("JSON 草稿无效：" + error.Message, true); return; }
        Refresh(false);
    }
    private void RequireSource()
    { if (_invalid || (_source.Text ?? "") != _snapshot) throw new InvalidOperationException("请先 Ctrl+Enter 确认或放弃 JSON 草稿。"); }
    private void Refresh(bool canonical)
    {
        _timer.Stop(); _sync = true;
        try
        {
            if (canonical) _source.Text = _session.Source;
            _snapshot = _source.Text ?? ""; _index = new JsonSourceIndex(_snapshot); _invalid = false; _rows.IsEnabled = true;
            RebuildRows(); _result.Text = "修改后请检查模型。未装配完整的草稿不能保存或执行。";
            Feedback("已同步 · " + Definition.Name, false);
        }
        finally { _sync = false; }
        SourcePosition(); AutoSaveComposite();
    }
    private void Feedback(string text, bool error)
    { _feedback.Text = text; _feedback.Foreground = error ? EditorTheme.Error : EditorTheme.TextSub; _status(text); }
    private void SourcePosition()
    {
        string text = _source.Text ?? ""; int line = 1, column = 1;
        for (int i = 0; i < Math.Clamp(_source.CaretIndex, 0, text.Length); i++)
            if (text[i] == '\n') { line++; column = 1; } else column++;
        _position.Text = $"行 {line} · 列 {column}";
        if (!_sync && !_revealing && !_invalid && text == _snapshot && _source.IsKeyboardFocusWithin && _index?.At(_source.CaretIndex) is { } range)
            PaintSelection(range.Path, true);
    }
    private void Reveal(string[] path)
    {
        if (_sync || _invalid || (_source.Text ?? "") != _snapshot) return;
        PaintSelection(path, false);
        if (_index?.Find(path) is not { } range) return;
        _revealing = true;
        try { EditorJsonSourceView.Reveal(_source, range); }
        finally { _revealing = false; }
    }
}