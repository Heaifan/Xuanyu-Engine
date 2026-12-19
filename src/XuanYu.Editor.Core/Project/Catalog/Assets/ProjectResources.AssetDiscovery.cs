namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public IReadOnlyList<ProjectAssetDescriptor> DiscoverAssets() => ProjectCatalog.Read(Project)
        .Descendants().Where(node => ProjectResourceTypes.CanRegister(node.Kind))
        .Select(node => new ProjectAssetDescriptor(ProjectAssetClassification.Classify(node),
            ReadRegistered(node.Path)?.ToString("D"), node.Name, node.Path)).ToArray();

    public ProjectAssetDescriptor? ResolveAsset(Guid id)
    {
        var matches = DiscoverAssets().Where(asset => asset.Id == id.ToString("D")).Take(2).ToArray();
        if (matches.Length > 1) throw new InvalidDataException($"重复资产 GUID：{id:D}");
        return matches.SingleOrDefault();
    }
}