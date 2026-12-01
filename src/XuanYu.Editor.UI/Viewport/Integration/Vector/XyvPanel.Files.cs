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
            var files = await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                { Title = "打开 SVG", AllowMultiple = false, FileTypeFilter = [SvgType] });
            if (files.Count != 0) OpenLibraryAsset(LocalPath(files[0]));
        }
        catch (Exception error) { _status.Text = $"XYV 打开失败：{error.Message}"; }
    }
    private async Task ExportExternalAsync(XyvDocument document, string name)
    {
        var file = await TopLevel.GetTopLevel(this)!.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            { Title = "导出新 SVG", SuggestedFileName = name+".svg", DefaultExtension = "svg", FileTypeChoices = [SvgType] });
        if (file is null) return;
        string path = LocalPath(file);
        if (!string.Equals(Path.GetExtension(path), ".svg", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("请选择 .svg 扩展名。");
        var output=document.CreateStandaloneSnapshot();
        using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        output.SaveEditable(target);
        _status.Text = $"XYV 已导出：{path}";
    }
    private static string LocalPath(IStorageFile file) => file.TryGetLocalPath()
        ?? throw new NotSupportedException("当前仅支持本地 SVG 文件。");
}