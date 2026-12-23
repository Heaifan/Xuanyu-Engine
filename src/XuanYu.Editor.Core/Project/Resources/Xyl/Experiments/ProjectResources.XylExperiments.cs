using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public const string XylExperimentExtension = ".xyexp";

    public IReadOnlyList<string> XylExperimentFiles() => ProjectCatalog.Read(Project).Descendants()
        .Where(n => n.Kind == ProjectResourceKind.XylExperiment).Select(n => n.Path).ToArray();

    public string CreateXylExperiment(string name, XylExperimentAsset asset, string? parent = null)
    {
        name = ProjectFileFormats.CanonicalName(name.Trim());
        if (name.EndsWith(XylExperimentExtension, StringComparison.OrdinalIgnoreCase))
            name = name[..^XylExperimentExtension.Length];
        name = ProjectResourcePaths.FolderName(name);
        string directory = parent ?? EnsureStarterFolder(EnsureBoundStarterFolder("Lab", FolderSystem.Xyl), "Experiments");
        string path = Destination(directory, name + XylExperimentExtension);
        RequireVacant(path);
        WriteExperimentText(path, XylExperimentAssetJson.Serialize(asset));
        return path;
    }

    public (Guid AssetId, XylExperimentAsset Asset) OpenXylExperiment(string path)
    {
        string file = ResourcePath(path);
        if (ProjectResourceTypes.Classify(Path.GetFileName(file), false) != ProjectResourceKind.XylExperiment)
            throw new ArgumentException("请选择 XYL 实验资产。", nameof(path));
        var asset = XylExperimentAssetJson.Deserialize(File.ReadAllText(file));
        return (Register(file), asset);
    }

    public string UpdateXylExperiment(Guid id, XylExperimentAsset asset)
    {
        var paths = XylExperimentFiles().Where(path => ReadRegistered(path) == id).Take(2).ToArray();
        if (paths.Length != 1) throw new InvalidOperationException("实验资产已删除或身份重复，请另存为。");
        string path = ResourcePath(paths[0]);
        WriteXylSource(path, XylExperimentAssetJson.Serialize(asset));
        return path;
    }
}