using System.IO.Compression;
using System.Text.Json;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private static bool IsXylExperimentProject(string path)
    {
        string extension = ProjectFileFormats.CanonicalExtension(path);
        if (extension == XylExperimentExtension) return true;
        if (extension is not (".zip" or ".json")) return false;
        try
        {
            if (extension == ".json")
                return HasExperimentMarker(File.ReadAllText(path), "kind", "experiment");
            using var archive = ZipFile.OpenRead(path);
            string? manifest = ReadExperimentEntry(archive, "manifest.json");
            return manifest is not null && HasExperimentMarker(manifest, "format", "XYLabProject");
        }
        catch (JsonException) { return false; }
        catch (InvalidDataException) { return false; }
    }

    private static bool HasExperimentMarker(string source, string field, string value)
    {
        using var document = JsonDocument.Parse(source);
        var root = document.RootElement;
        return root.ValueKind == JsonValueKind.Object && root.TryGetProperty(field, out var marker) &&
            marker.ValueKind == JsonValueKind.String && marker.GetString() == value;
    }

    public string ImportXylExperimentProject(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        if (!Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            return CreateExperimentProject(name, XylExperimentAssetJson.Deserialize(File.ReadAllText(path)), rebind: true);
        using var archive = ZipFile.OpenRead(path);
        using var manifest = JsonDocument.Parse(ReadExperimentEntry(archive, "manifest.json") ??
            throw new InvalidDataException("缺少实验工程清单 manifest.json。"));
        var root = manifest.RootElement;
        if (root.GetProperty("format").GetString() != "XYLabProject" || root.GetProperty("version").GetInt32() != 1)
            throw new InvalidDataException("不支持的 XYLab ZIP 工程协议。");
        var asset = XylExperimentAssetJson.Deserialize(ReadExperimentEntry(archive, "Experiments/Experiment.xylexperiment") ??
            ReadExperimentEntry(archive, "Experiments/Experiment.xyexp") ??
            throw new InvalidDataException("缺少实验工程配置与结果。"));
        return CreateExperimentProject(name, asset, rebind: true,
            ReadExperimentEntry(archive, "Reports/report.html"), ReadExperimentEntry(archive, "Reports/raw.csv"),
            ReadExperimentEntry(archive, "Reports/summary.svg"));
    }

    private static string? ReadExperimentEntry(ZipArchive archive, string path)
    {
        var entry = archive.GetEntry(path);
        if (entry is null) return null;
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }
}