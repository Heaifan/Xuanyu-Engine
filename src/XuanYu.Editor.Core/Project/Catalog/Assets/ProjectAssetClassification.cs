namespace XuanYu.Editor.Xya;

internal static class ProjectAssetClassification
{
    public static ProjectAssetKind Classify(ProjectFileNode node) => node.Kind switch
    {
        ProjectResourceKind.Json when node.IsXysPackage => ProjectAssetKind.XysPackage,
        ProjectResourceKind.Json => ProjectAssetKind.Json,
        ProjectResourceKind.XylObject => ProjectAssetKind.XylObject,
        ProjectResourceKind.XylModel => ProjectAssetKind.XylModel,
        ProjectResourceKind.XylCompositeModel => ProjectAssetKind.XylCompositeModel,
        ProjectResourceKind.XylExperiment => ProjectAssetKind.XylExperiment,
        ProjectResourceKind.XyrWorkflow => ProjectAssetKind.XyrWorkflow,
        ProjectResourceKind.Vector => ProjectAssetKind.Vector,
        ProjectResourceKind.Image => ProjectAssetKind.Image,
        ProjectResourceKind.Scene => ProjectAssetKind.Scene,
        ProjectResourceKind.Elevation => ProjectAssetKind.Elevation,
        ProjectResourceKind.Text => ProjectAssetKind.Text,
        _ => ProjectAssetKind.Other
    };
}