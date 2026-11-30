using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private static readonly FilePickerFileType SvgType = new("SVG") { Patterns = ["*.svg"] };

    private async Task OpenAsync()
    {
        try
        {
            var top = TopLevel.GetTopLevel(this)!;
            var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                { Title = "打开 SVG", AllowMultiple = false, FileTypeFilter = [SvgType] });
            if (files.Count == 0) return;
            using var source = File.OpenRead(LocalPath(files[0]));
            var document = NewDocument();
            document.Open(source);
            OpenPage(document, Path.GetFileNameWithoutExtension(LocalPath(files[0])));
        }
        catch (Exception error) { _status.Text = $"XYV 打开失败：{error.Message}"; }
    }

    private async Task ExportAsync()
    {
        try
        {
            var top = TopLevel.GetTopLevel(this)!;
            var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                { Title = "导出新 SVG（不得覆盖）", SuggestedFileName = "New.svg", DefaultExtension = "svg",
                    FileTypeChoices = [SvgType], ShowOverwritePrompt = false });
            if (file is null) return;
            string path = LocalPath(file);
            if (!string.Equals(Path.GetExtension(path), ".svg", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("请选择 .svg 扩展名。");
            PrepareSourceEdit();
            if (!_document.HasDrawable) throw new InvalidOperationException("空画布不能导出。");
            using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            _document.Export(target);
            _status.Text = $"XYV 已导出：{path}";
        }
        catch (Exception error) { _status.Text = $"XYV 导出失败：{error.Message}"; }
    }

    private static string LocalPath(IStorageFile file) => file.TryGetLocalPath()
        ?? throw new NotSupportedException("当前仅支持本地 SVG 文件。");
}