namespace XuanYu.Editor.Xya;

public enum ProjectResourceKind
{
    Directory, ProjectManifest, IdentityMetadata, Vector, Scene, Json, Image, Elevation, Text, Other, XylObject,
    XylModel, XylCompositeModel, XylExperiment, XyrWorkflow, XysAsset
}

public static class ProjectResourceTypes
{
    public static ProjectResourceKind Classify(string name, bool directory)
    {
        if (directory) return ProjectResourceKind.Directory;
        if (ProjectFileFormats.IsManifestName(name))
            return ProjectResourceKind.ProjectManifest;
        return ProjectFileFormats.CanonicalExtension(name) switch
        {
            ".asset-id" => ProjectResourceKind.IdentityMetadata,
            ".svg" => ProjectResourceKind.Vector,
            ProjectFileFormats.SceneExtension => ProjectResourceKind.Scene,
            ".json" => ProjectResourceKind.Json,
            XuanYu.World.Xys.XysAssetDocument.Extension => ProjectResourceKind.XysAsset,
            ProjectResources.XylObjectExtension => ProjectResourceKind.XylObject,
            ProjectResources.XylModelExtension => ProjectResourceKind.XylModel,
            ProjectResources.XylCompositeModelExtension => ProjectResourceKind.XylCompositeModel,
            ProjectResources.XylExperimentExtension => ProjectResourceKind.XylExperiment,
            ProjectResources.XyrWorkflowExtension => ProjectResourceKind.XyrWorkflow,
            ".png" or ".jpg" or ".jpeg" => ProjectResourceKind.Image,
            ".hgt" => ProjectResourceKind.Elevation,
            ".txt" or ".md" or ".xml" => ProjectResourceKind.Text,
            _ => ProjectResourceKind.Other
        };
    }

    public static bool IsXylModel(ProjectResourceKind kind) => kind is
        ProjectResourceKind.XylModel or ProjectResourceKind.XylCompositeModel;

    public static bool CanRegister(ProjectResourceKind kind) => kind is not
        (ProjectResourceKind.Directory or ProjectResourceKind.ProjectManifest or ProjectResourceKind.IdentityMetadata);

    public static string Label(ProjectResourceKind kind) => kind switch
    {
        ProjectResourceKind.Directory => "文件夹",
        ProjectResourceKind.ProjectManifest => "项目清单",
        ProjectResourceKind.IdentityMetadata => "身份元数据",
        ProjectResourceKind.Vector => "矢量资源",
        ProjectResourceKind.Scene => "场景资源",
        ProjectResourceKind.Json => "JSON 数据",
        ProjectResourceKind.XysAsset => "XYS 独立资产",
        ProjectResourceKind.XylObject => "XYL 对象",
        ProjectResourceKind.XylModel => "XYL 基础模型",
        ProjectResourceKind.XylCompositeModel => "XYL 复合模型",
        ProjectResourceKind.XylExperiment => "XYL 实验",
        ProjectResourceKind.XyrWorkflow => "XYR 机制",
        ProjectResourceKind.Image => "图像资源",
        ProjectResourceKind.Elevation => "高程数据",
        ProjectResourceKind.Text => "文本资源",
        _ => "其他文件"
    };
}