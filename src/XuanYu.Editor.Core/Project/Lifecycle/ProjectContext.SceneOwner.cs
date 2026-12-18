namespace XuanYu.Editor.Xya;

public sealed partial class ProjectContext
{
    internal static (string Root, string Path) LocateScene(string path)
    {
        string file = Path.GetFullPath(path);
        if (ProjectFileFormats.CanonicalExtension(file) != ProjectFileFormats.SceneExtension)
            throw new ArgumentException("请选择 .xyscn 场景资源。", nameof(path));
        if (!File.Exists(file)) throw new FileNotFoundException("场景文件不存在。", file);
        for (string? root = Path.GetDirectoryName(file); root is not null; root = Path.GetDirectoryName(root))
        {
            string manifest;
            try { manifest = ProjectFileFormats.ManifestPath(root); }
            catch (UnauthorizedAccessException) { continue; }
            if (!File.Exists(manifest)) continue;
            _ = ReadManifest(manifest);
            return (root, ProjectResourcePaths.Existing(root, file, false));
        }
        throw new InvalidOperationException("该场景不属于 XYE 项目。请先创建或打开项目，再通过 XYA 将场景及其依赖资源导入项目，随后打开项目内的场景。");
    }
}