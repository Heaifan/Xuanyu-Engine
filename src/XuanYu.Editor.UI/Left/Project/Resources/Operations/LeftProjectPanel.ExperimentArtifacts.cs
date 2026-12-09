using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal async Task<string?> ExportExperimentArtifactAsync(ProjectResources resources, string name, bool chart,
        Action<string, Stream> write)
    {
        RequireFileManager();
        var owner = TopLevel.GetTopLevel(this) ?? throw new InvalidOperationException("找不到所属窗口。");
        FilePickerFileType[] choices = chart ? [new("SVG 矢量图") { Patterns = ["*.svg"] }, new("PNG 位图") { Patterns = ["*.png"] }] :
            [new("HTML 分析报告") { Patterns = ["*.html"] }, new("CSV 原始样本") { Patterns = ["*.csv"] }];
        string extension = chart ? "svg" : "html";
        var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = chart ? "导出当前图表" : "导出实验成果（全部记录）", SuggestedFileName = name + "." + extension,
            DefaultExtension = extension, FileTypeChoices = choices
        });
        if (file is null) return null;
        if (!ReferenceEquals(resources, Context.Resources)) throw new InvalidOperationException("当前项目已改变。");
        RequireFileManager();
        string path = file.TryGetLocalPath() ?? throw new NotSupportedException("仅支持本地文件。");
        if (Path.GetExtension(path).Length == 0) path += "." + extension;
        string kind = Path.GetExtension(path).ToLowerInvariant();
        if (chart ? kind is not (".svg" or ".png") : kind is not (".html" or ".csv"))
            throw new ArgumentException("请使用所选成果格式的扩展名。");
        string result = resources.ExportXylExperimentArtifact(path, output => write(kind, output));
        _wb.Log.Write($"[XYA/实验成果] {result}");
        return result;
    }
}