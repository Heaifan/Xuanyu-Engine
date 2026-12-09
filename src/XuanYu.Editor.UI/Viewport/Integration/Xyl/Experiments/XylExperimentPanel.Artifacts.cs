using System.Text;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private async void ExportExperimentReport()
    {
        try
        {
            RequireExperimentIdle();
            var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
            var commands = _commands ?? throw new InvalidOperationException("请先打开项目。");
            var asset = SnapshotExperiment();
            string name = ExperimentExportName(resources);
            string? path = await commands.ExportExperimentArtifactAsync(resources, name, false, (extension, stream) =>
            {
                string content = extension == ".csv" ? XylExperimentReport.Csv(asset) : XylExperimentReport.Html(asset, name);
                using var writer = new StreamWriter(stream, new UTF8Encoding(extension == ".csv"), leaveOpen: true);
                writer.Write(content);
            });
            if (path is not null) SetOperationNotice("实验成果导出成功：" + Path.GetFileName(path));
        }
        catch (Exception error) { SetOperationNotice("成果导出失败：" + error.Message, error: true); }
    }

    private async void CopyExperimentCsv()
    {
        try
        {
            RequireExperimentIdle();
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard ?? throw new InvalidOperationException("剪贴板不可用。");
            await clipboard.SetTextAsync(XylExperimentReport.Csv(SnapshotExperiment()));
            SetOperationNotice("已复制全部记录的 CSV 样本");
        }
        catch (Exception error) { SetOperationNotice("复制失败：" + error.Message, error: true); }
    }

    private async void ExportExperimentPlot(string title, XylExperimentResultPlot plot, XylExperimentPlotLegend[] legend)
    {
        try
        {
            RequireExperimentIdle();
            var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
            var commands = _commands ?? throw new InvalidOperationException("请先打开项目。");
            string? path = await commands.ExportExperimentArtifactAsync(resources, "XYLab-Chart", true,
                (extension, output) => plot.WriteExport(extension, output, title, legend));
            if (path is not null) SetOperationNotice("图表导出成功：" + Path.GetFileName(path));
        }
        catch (Exception error) { SetOperationNotice("图表导出失败：" + error.Message, error: true); }
    }
}