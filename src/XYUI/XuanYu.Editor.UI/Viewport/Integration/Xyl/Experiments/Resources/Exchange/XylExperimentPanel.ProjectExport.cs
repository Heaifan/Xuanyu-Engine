namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private string ExperimentExportName(XuanYu.Editor.Xya.ProjectResources resources) =>
        _experimentAssetId is Guid id && resources.InspectReferences().Find(id) is string path
            ? Path.GetFileNameWithoutExtension(path) : "未命名实验";

    private async void ExportExperimentProject()
    {
        try
        {
            RequireExperimentIdle();
            var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
            var commands = _commands ?? throw new InvalidOperationException("请先打开项目。");
            ApplySettings();
            string name = ExperimentExportName(resources);
            string? output = await commands.ExportExperimentAssetAsync(resources, SnapshotExperiment(), name);
            if (output is not null && ReferenceEquals(_resources, resources))
                SetOperationNotice("实验工程导出成功：" + Path.GetFileName(output));
        }
        catch (Exception error) { _status("实验导出失败：" + error.Message); SetOperationNotice("导出失败：" + error.Message, error: true); }
    }
}