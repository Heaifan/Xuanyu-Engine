using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private static readonly FilePickerFileType JsonType = new("XYS JSON") { Patterns = ["*.json"] };
    private async Task OpenAsync()
    {
        try
        {
            RequireValidSource(); var files = await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            { Title = "打开 XYS JSON", AllowMultiple = false, FileTypeFilter = [JsonType] });
            if (files.Count == 0) return;
            string path = LocalPath(files[0]);
            if (_path is null && _document.CanUndo) { Status("当前资源尚未保存，请先保存或使用批量导入。"); return; }
            _document.Open(File.ReadAllText(path)); _path = path; _resource = _field = _v2Field = ""; Refresh(true);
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
    private async Task CopyAsync() { try { if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(_source.Text ?? ""); } catch (Exception e) { Status(e.Message); } }
    private static string LocalPath(IStorageFile file) => file.TryGetLocalPath() ?? throw new NotSupportedException("仅支持本地 JSON 文件。");
}