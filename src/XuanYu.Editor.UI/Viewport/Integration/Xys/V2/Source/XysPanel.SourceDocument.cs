using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private string _sourceSnapshot = "";
    private void UpdateSourcePosition()
    {
        string text = _source.Text ?? ""; int line = 1, column = 1;
        for (int i = 0; i < Math.Clamp(_source.CaretIndex, 0, text.Length); i++)
            if (text[i] == '\n') { line++; column = 1; } else column++;
        _sourcePosition.Text = $"行 {line} · 列 {column} · JSON";
    }
    private void SyncSource()
    {
        _timer.Stop(); _syncing = true;
        try { _sourceSnapshot = _document.Source; _source.Text = _sourceSnapshot; _draft = false; IndexSource(); }
        finally { _syncing = false; }
        _sourceFeedback.Foreground = EditorTheme.TextSub; _sourceFeedback.Text = "JSON 已同步";
    }
    private bool FlushSource()
    {
        _timer.Stop(); if (!_draft) return true;
        try
        {
            bool changed = _document.ApplySource(_source.Text ?? "");
            _sourceSnapshot = _source.Text ?? ""; _draft = false; IndexSource();
            _sourceFeedback.Foreground = EditorTheme.TextSub; _sourceFeedback.Text = "JSON 已同步";
            if (changed) FinishSourceChange(false); else Status("JSON 已同步");
            SelectFromSource(); return true;
        }
        catch (Exception e) { _sourceFeedback.Foreground = Brushes.IndianRed; _sourceFeedback.Text = $"JSON 无效：{e.Message} · 保留上次有效数据"; Status(_sourceFeedback.Text!); return false; }
    }
    private void FinishSourceChange(bool sync)
    {
        Refresh(sync); AutoSave();
    }
    private void History(bool redo) => Run(() =>
    {
        if (_draft && !FlushSource()) { if (!redo) { SyncSource(); Refresh(false); } return; }
        if (redo ? _document.Redo() : _document.Undo()) FinishSourceChange(true);
    });
    private void HandleKeys(object? sender, KeyEventArgs e)
    {
        if ((e.KeyModifiers & KeyModifiers.Control) == 0) return;
        switch (e.Key)
        {
            case Key.S: e.Handled = true; _ = SaveAsync(false); break;
            case Key.Z: e.Handled = true; History((e.KeyModifiers & KeyModifiers.Shift) != 0); break;
            case Key.Y: e.Handled = true; History(true); break;
            case Key.F: e.Handled = true; _search.Focus(); break;
        }
    }
}