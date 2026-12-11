using System.IO.Compression;
using System.Text;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public string ExportXylExperimentProject(string destination, XylExperimentAsset asset, string? experimentName = null)
    {
        string path = Path.GetFullPath(destination);
        if (Inside(Project.RootPath, path)) throw new ArgumentException("请选择项目外的导出位置。");
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".json" or ".zip")) throw new ArgumentException("实验工程导出支持 JSON 或 ZIP。");
        string source = XylExperimentAssetJson.Serialize(asset);
        RequireVacant(path);
        WriteFile(path, output =>
        {
            if (extension == ".json") output.Write(Encoding.UTF8.GetBytes(source));
            else WriteExperimentArchive(output, asset, source, experimentName ?? Path.GetFileNameWithoutExtension(path));
        }, false);
        return path;
    }

    private static void WriteExperimentArchive(Stream output, XylExperimentAsset asset, string source, string experimentName)
    {
        using var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
        WriteArchiveText(archive, "manifest.json", """{"format":"XYLabProject","version":1}""");
        WriteArchiveText(archive, "Experiments/Experiment.xylexperiment", source);
        archive.CreateEntry("Objects/"); archive.CreateEntry("Models/"); archive.CreateEntry("Reports/");
        WriteArchiveText(archive, "Reports/report.html", XylExperimentReport.Html(asset, experimentName));
        WriteArchiveText(archive, "Reports/raw.csv", XylExperimentReport.Csv(asset));
        WriteArchiveText(archive, "Reports/summary.svg", XylExperimentReport.SvgSummary(asset));
        _ = WriteExperimentMaterialSources(asset.Configuration, (folder, name, material) =>
        {
            // ZIP v1 是交换协议，内部文件名继续兼容旧版读取器。
            string extension = Path.GetExtension(name) switch
            {
                XylObjectExtension => ".xylobj",
                XylModelExtension => ".xylmodel",
                XylCompositeModelExtension => ".xylcomposite",
                var value => value
            };
            string path = folder + "/" + Path.ChangeExtension(name, extension);
            Guid id = Guid.NewGuid();
            WriteArchiveText(archive, path, material);
            WriteArchiveText(archive, path + AssetIdentityFile.Suffix, id.ToString("D"));
            return id;
        });
    }

    private static void WriteArchiveText(ZipArchive archive, string path, string text)
    {
        using var writer = new StreamWriter(archive.CreateEntry(path).Open(), new UTF8Encoding(false));
        writer.Write(text);
    }
}