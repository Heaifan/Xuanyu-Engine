namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public IReadOnlyList<ProjectAssetDescriptor> QueryAssets(ProjectAssetKind? kind = null,
        ProjectAssetSystem? system = null, string? directory = null)
    {
        string root = Path.GetFullPath(Project.RootPath);
        string scope = directory is null ? root : Path.GetFullPath(directory, root);
        if (!IsWithin(root, scope)) throw new ArgumentException("查询目录超出工程范围", nameof(directory));
        return DiscoverAssets().Where(asset =>
            (!kind.HasValue || asset.Kind == kind.Value) &&
            (!system.HasValue || AssetSystem(asset.Kind) == system.Value) &&
            IsWithin(scope, asset.SourcePath)).ToArray();
    }

    private static bool IsWithin(string directory, string path)
    {
        string relative = Path.GetRelativePath(directory, path);
        return !Path.IsPathRooted(relative) && relative != ".." &&
            !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    private static ProjectAssetSystem AssetSystem(ProjectAssetKind kind) => kind switch
    {
        ProjectAssetKind.XysPackage or ProjectAssetKind.XysValueType or ProjectAssetKind.XysProperty
            or ProjectAssetKind.XysComponent or ProjectAssetKind.XysTemplate => ProjectAssetSystem.Xys,
        ProjectAssetKind.XylObject or ProjectAssetKind.XylModel or ProjectAssetKind.XylCompositeModel
            or ProjectAssetKind.XylExperiment => ProjectAssetSystem.Xyl,
        ProjectAssetKind.XyrWorkflow => ProjectAssetSystem.Xyr,
        ProjectAssetKind.Vector or ProjectAssetKind.Image => ProjectAssetSystem.Xyv,
        _ => ProjectAssetSystem.Xya
    };
}