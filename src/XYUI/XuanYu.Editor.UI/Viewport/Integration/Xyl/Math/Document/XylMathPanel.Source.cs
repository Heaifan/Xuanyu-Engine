using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using XuanYu.Editor.Source;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private readonly TextBox _source = new() { AcceptsReturn = true, AcceptsTab = true,
        FontFamily = EditorFontStyles.Code, FontSize = EditorFontStyles.CodeBody, TextWrapping = TextWrapping.NoWrap };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly TextBlock _state = new() { FontFamily = EditorFontStyles.Ui, FontSize = EditorFontStyles.Caption },
        _position = new() { FontFamily = EditorFontStyles.Ui, FontSize = EditorFontStyles.Caption };
    private string _snapshot = "";
    private bool _syncing, _invalid;

    private Control BuildSource() => new EditorJsonSourceView(_source, _state, _position,
        "模型 JSON", () => Run(() => { FlushSource(); RequireSource(); Refresh(true); }), () => Refresh(true), _status);
    private void WireSource() => EditorJsonSourceView.BindConfirmed(_source, _timer, () =>
    {
        if (_syncing || _formDraft) return false;
        // TextChanged can arrive after a programmatic source update has completed.
        if (!_invalid && (_source.Text ?? "") == _snapshot)
        {
            SetTableReadOnly(false); Feedback("JSON 已同步", false); return false;
        }
        SetTableReadOnly(true); Feedback("JSON 草稿 · Ctrl+Enter 确认", false);
        return true;
    }, () => Run(FlushSource), UpdatePosition);
    private void FlushSource()
    {
        _timer.Stop();
        if (_syncing || _formDraft) return;
        string text = _source.Text ?? "";
        if (text == _snapshot)
        {
            if (_invalid) Refresh(false);
            else { SetTableReadOnly(false); Feedback("JSON 已同步", false); }
            return;
        }
        try { _session.ApplySource(text); }
        catch (Exception error)
        {
            _invalid = true; SetTableReadOnly(true); ShowResultError("JSON 草稿无效；保留上次有效声明。");
            RefreshGraph();
            Feedback(error.Message, true); return;
        }
        Refresh(false);
    }
    private void RequireSource()
    {
        if ((_source.Text ?? "") != _snapshot)
            throw new InvalidOperationException("请先 Ctrl+Enter 确认或放弃 JSON 草稿。");
        if (_inspectorPending?.Invoke() == true) _commitInspector?.Invoke();
        if (!_invalid && HasPendingNames) ApplyTable();
        if (_invalid || _formDraft) throw new InvalidOperationException("请先修复或放弃当前草稿。");
    }
    private void Refresh(bool source)
    {
        _timer.Stop(); _syncing = true;
        try
        {
            if (source) _source.Text = _session.Source;
            _snapshot = _source.Text ?? ""; _invalid = _formDraft = false; _source.IsReadOnly = false;
        }
        finally { _syncing = false; }
        string? field = _selectedField;
        RefreshTable(); IndexSource(); RefreshGraph(); RestoreGraphTableSelection(field);
        UpdatePosition(); ReportModelSave();
    }
    private void UpdatePosition()
    {
        string text = _source.Text ?? ""; int line = 1, column = 1;
        for (int i = 0; i < Math.Clamp(_source.CaretIndex, 0, text.Length); i++)
            if (text[i] == '\n') { line++; column = 1; } else column++;
        _position.Text = $"行 {line} · 列 {column} · JSON";
        SelectFromSource();
    }
    private void Feedback(string text, bool error)
    { _state.Text = text; _state.Foreground = error ? EditorTheme.Error : EditorTheme.TextSub; _status(text); }
    private void History(bool redo)
    {
        RequireSource();
        if (redo ? _session.Redo() : _session.Undo())
        {
            ApplyGraphRenames(); Refresh(true);
            if (_session.LastRenames.Count > 0 && !_source.IsKeyboardFocusWithin &&
                _graph.Nodes.FirstOrDefault(n => KeyOf(n) == _graphSelection) is { } node) FocusGraphNode(node);
        }
        else _status(redo ? "没有可重做的操作" : "没有可撤销的操作");
    }
}