using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private static readonly FilePickerFileType JsonType = new("XYS JSON") { Patterns = ["*.json"] };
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
        try { _sourceSnapshot = _document.Source; _source.Text = _sourceSnapshot; _draft = false; }
        finally { _syncing = false; }
        _sourceFeedback.Foreground = EditorTheme.TextSub; _sourceFeedback.Text = "JSON 已同步";
    }
    private bool FlushSource()
    {
        _timer.Stop(); if (!_draft) return true;
        try
        {
            bool changed = _document.ApplySource(_source.Text ?? "");
            _sourceSnapshot = _source.Text ?? ""; _draft = false;
            _sourceFeedback.Foreground = EditorTheme.TextSub; _sourceFeedback.Text = "JSON 已同步";
            if (changed) { Refresh(false); AutoSave(); } else Status("JSON 已同步");
            return true;
        }
        catch (Exception e) { _sourceFeedback.Foreground = Brushes.IndianRed; _sourceFeedback.Text = $"JSON 无效：{e.Message} · 保留上次有效数据"; Status(_sourceFeedback.Text!); return false; }
    }
    private void History(bool redo) => Run(() =>
    {
        if (_draft && !FlushSource()) { if (!redo) { SyncSource(); Refresh(false); } return; }
        if (redo ? _document.Redo() : _document.Undo()) { Refresh(true); AutoSave(); }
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
    private async Task OpenAsync()
    {
        try
        {
            RequireValidSource();
            var files = await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            { Title = "打开 XYS JSON", AllowMultiple = false, FileTypeFilter = [JsonType] });
            if (files.Count == 0) return;
            string path = LocalPath(files[0]);
            if (_path is null && _document.CanUndo) { Status("当前资源尚未保存，请先保存或使用批量导入。"); return; }
            _document.Open(File.ReadAllText(path)); _path = path; _resource = _field = ""; Refresh(true);
        }
        catch (Exception e) { Status(e.Message); }
    }
    private async Task SaveAsync(bool choose)
    {
        try
        {
            RequireValidSource();
            if (choose || _path is null)
            {
                var file = await TopLevel.GetTopLevel(this)!.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                { Title = "保存 XYS JSON", SuggestedFileName = "entities.json", DefaultExtension = "json", FileTypeChoices = [JsonType] });
                if (file is null) return;
                string path = LocalPath(file); _document.Save(path); _path = path;
            }
            else _document.Save(_path);
            Status("已保存：" + _path);
        }
        catch (Exception e) { Status(e.Message); }
    }
    private void AutoSave()
    {
        if (_path is null) return;
        try { _document.Save(_path); Status("已自动保存：" + _path); }
        catch (Exception e) { Status("自动保存失败：" + e.Message); }
    }
    private async Task CopyAsync()
    {
        try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(_source.Text ?? ""); }
        catch (Exception e) { Status(e.Message); }
    }
    private static string LocalPath(IStorageFile file) => file.TryGetLocalPath() ?? throw new NotSupportedException("仅支持本地 JSON 文件。");
}