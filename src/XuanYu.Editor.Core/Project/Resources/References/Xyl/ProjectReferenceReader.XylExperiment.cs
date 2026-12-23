using System.Text.Json;

namespace XuanYu.Editor.Xya;

internal static partial class ProjectReferenceReader
{
    public static ProjectReference[] ReadExperimentSources(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        if (root.GetProperty("version").GetInt32() != 1 || root.GetProperty("kind").GetString() != "experiment")
            throw new InvalidDataException("不支持的实验资产协议。");
        var configuration = root.GetProperty("configuration");
        if (configuration.GetProperty("version").GetInt32() != 1)
            throw new InvalidDataException("不支持的实验配置版本。");
        // v1 embeds material snapshots; assetId records their source, not a runtime dependency.
        return ReadMaterials("objects", ProjectResourceKind.XylObject)
            .Concat(ReadMaterials("models", ProjectResourceKind.XylModel)).Distinct().ToArray();

        IEnumerable<ProjectReference> ReadMaterials(string name, ProjectResourceKind kind) =>
            configuration.GetProperty(name).EnumerateArray().Select(item =>
                ById(path, item.GetProperty("assetId").GetGuid()) with { ExpectedKind = kind });
    }
}