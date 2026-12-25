using Avalonia.Controls;
using Avalonia.Threading;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private readonly DispatcherTimer _sourceTimer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private string _acceptedSource = "";
    private bool _syncingSource, _sourceDraft, _sourceExternalChange;

    private void WireObjectSource()
    {
        _sourceTimer.Tick += (_, _) => Run(ApplyObjectSource);
        _json.TextArea.Caret.PositionChanged += (_, _) => { UpdateObjectSourcePosition(); SelectObjectFromSource(); };
        _json.TextChanged += (_, _) =>
        {
            _sourceTimer.Stop();
            if (_syncingSource) return;
            _sourceExternalChange = false;
            _sourceDraft = (_json.Text ?? "") != _acceptedSource;
            SourceFeedback(_sourceDraft ? "JSON 草稿 · 正在校验…" : "JSON 已同步", false);
            UpdateObjectSourcePosition();
            if (_sourceDraft) _sourceTimer.Start();
        };
        _json.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter && e.KeyModifiers == Avalonia.Input.KeyModifiers.Control)
            { e.Handled = true; Run(ApplyObjectSource); }
        };
    }
    private void ApplyObjectSource()
    {
        _sourceTimer.Stop();
        string text = _json.Text ?? "";
        if (_sourceExternalChange || !_sourceDraft || text == _acceptedSource) return;
        if (string.IsNullOrWhiteSpace(text))
        { SourceFeedback("源码为空 · 保留有效数据，请粘贴 JSON", false); return; }
        if (_fieldPending?.Invoke() == true || _descriptionPending?.Invoke() == true)
        { SourceFeedback("请先确认或放弃表格/检查器草稿。", true); return; }
        var previous = _objects.Objects.Select(o => o.Id).ToHashSet();
        try { ConfirmObjectDefinition(text); }
        catch (Exception error) { SourceFeedback("JSON 无效，保留有效数据：" + error.Message, true); return; }
        _acceptedSource = text; _sourceDraft = false; IndexObjectSource();
        RefreshObjectSourceRows(previous);
        SelectObjectFromSource(); SaveConfirmedObjects(); RefreshAssetSummary();
        SourceFeedback("JSON 已同步", false); PersistWorkspace();
    }
    private void RefreshObjectSourceRows(HashSet<Guid> previous)
    {
        var current = _objects.Objects.Select(o => o.Id).ToHashSet();
        _expanded.IntersectWith(current);
        foreach (var added in current) if (!previous.Contains(added)) _expanded.Add(added);
        _rendering = true;
        try
        {
            _rows.Children.Clear();
            if (_selected is { } id)
            {
                if (!current.Contains(id)) _selected = _property = null;
                else if (_property is { } key && !_objects.Get(id).Properties.Any(p => p.Id == key)) _property = null;
            }
        }
        finally { _rendering = false; }
        _selected ??= _objects.Objects.FirstOrDefault()?.Id;
        RenderRows(); Inspect();
    }
    private void RequireObjectClean()
    {
        if (_sourceDraft) throw new InvalidOperationException("请先完成或放弃对象 JSON 草稿。");
    }
    private void ObjectChanged(Guid id, bool refreshTree = false)
    {
        try { SaveEditedObject(id, refreshTree); }
        finally { UpdateDetails(); SyncObjectSource(); }
    }
    private void SyncObjectSource()
    {
        _sourceTimer.Stop(); _syncingSource = true;
        try { _acceptedSource = _objects.Source; if (_json.Text != _acceptedSource) _json.Text = _acceptedSource; _sourceDraft = _sourceExternalChange = false; }
        finally { _syncingSource = false; }
        IndexObjectSource(); UpdateObjectSourcePosition(); if (!_json.IsKeyboardFocusWithin) LocateObjectSource();
        RefreshAssetSummary();
        SourceFeedback("JSON 已同步", false);
    }
    private void UpdateObjectSourcePosition()
    {
        string text = _json.Text ?? ""; int line = 1, column = 1;
        for (int i = 0; i < Math.Clamp(_json.CaretOffset, 0, text.Length); i++)
            if (text[i] == '\n') { line++; column = 1; } else column++;
        _jsonPosition.Text = $"行 {line} · 列 {column} · JSON";
    }
    private void SourceFeedback(string text, bool error)
    { _jsonState.Text = text; _jsonState.Foreground = error ? EditorTheme.Error : EditorTheme.TextSub; _status(text); }
}