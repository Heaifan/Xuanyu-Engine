using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

internal static class ProjectAssetClassification
{
    public static ProjectAssetKind Classify(ProjectFileNode node) => node.Kind switch
    {
        ProjectResourceKind.Json when node.IsXysPackage => ProjectAssetKind.XysPackage,
        ProjectResourceKind.Json => ProjectAssetKind.Json,
        ProjectResourceKind.XysAsset => ClassifyXys(node.Path),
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
    private static ProjectAssetKind ClassifyXys(string path)
    {
        try
        {
            return XysAssetDocument.Load(path).Kind switch
            {
                "valueType" => ProjectAssetKind.XysValueType,
                "property" => ProjectAssetKind.XysProperty,
                "component" => ProjectAssetKind.XysComponent,
                "template" => ProjectAssetKind.XysTemplate,
                _ => ProjectAssetKind.Other
            };
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return ProjectAssetKind.Other;
        }
    }
}