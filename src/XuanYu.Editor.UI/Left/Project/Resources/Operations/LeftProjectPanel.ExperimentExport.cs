using Avalonia.Controls;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private async Task ExportExperimentResourceAsync(ProjectFileNode? target)
    {
        var node = OperationNodes(target).Single();
        if (node.Kind != ProjectResourceKind.XylExperiment) throw new InvalidOperationException("请选择实验资产。");
        var resources = RequireResources();
        var asset = resources.OpenXylExperiment(node.Path).Asset;
        await ExportExperimentAssetAsync(resources, asset, Path.GetFileNameWithoutExtension(node.Name));
    }

    internal async Task<string?> ExportExperimentAssetAsync(ProjectResources resources, XylExperimentAsset asset, string name)
    {
        RequireFileManager();
        var owner = TopLevel.GetTopLevel(this) ?? throw new InvalidOperationException("找不到所属窗口。");
        var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "导出 XYLab 实验工程", SuggestedFileName = name + ".zip", DefaultExtension = "zip",
            FileTypeChoices = [new FilePickerFileType("ZIP 实验工程") { Patterns = ["*.zip"] },
                new FilePickerFileType("JSON 实验工程") { Patterns = ["*.json"] }]
        });
        if (file is null) return null;
        if (!ReferenceEquals(resources, Context.Resources)) throw new InvalidOperationException("当前项目已改变。");
        RequireFileManager();
        string destination = file.TryGetLocalPath() ?? throw new NotSupportedException("仅支持本地文件。");
        if (Path.GetExtension(destination).Length == 0) destination += ".zip";
        string path = resources.ExportXylExperimentProject(destination, asset, name);
        _wb.Log.Write($"[XYA/实验导出] {path}");
        return path;
    }
}