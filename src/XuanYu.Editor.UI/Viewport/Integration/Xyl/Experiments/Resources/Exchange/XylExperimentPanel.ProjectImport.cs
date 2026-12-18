using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private async void ImportExperimentProject()
    {
        try
        {
            RequireExperimentIdle();
            var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
            var owner = TopLevel.GetTopLevel(this) ?? throw new InvalidOperationException("找不到所属窗口。");
            var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "导入 XYLab 实验工程", AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("XYLab 工程") { Patterns = ["*.zip", "*.json", "*.xyexp", "*.xylexperiment"] }]
            });
            if (files.Count == 0) return;
            string source = files[0].TryGetLocalPath() ?? throw new NotSupportedException("仅支持本地文件。");
            Run(() => ConfirmExperimentSwitch(() =>
            {
                if (!ReferenceEquals(_resources, resources)) throw new InvalidOperationException("当前项目已改变。");
                string path = resources.ImportXylExperimentProject(source);
                var (id, asset) = resources.OpenXylExperiment(path);
                _commands?.RefreshToolTree(path);
                LoadExperimentAsset(id, asset, path);
                SetOperationNotice("实验工程导入成功：" + Path.GetFileNameWithoutExtension(path));
            }));
        }
        catch (Exception error) { _status("实验导入失败：" + error.Message); SetOperationNotice("导入失败：" + error.Message, error: true); }
    }
}