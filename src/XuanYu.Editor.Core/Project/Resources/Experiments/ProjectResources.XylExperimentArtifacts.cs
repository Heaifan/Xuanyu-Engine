namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public string ExportXylExperimentArtifact(string destination, Action<Stream> write)
    {
        string path = Path.GetFullPath(destination);
        if (Inside(Project.RootPath, path)) throw new ArgumentException("请选择项目外的导出位置。");
        if (Path.GetExtension(path).ToLowerInvariant() is not (".html" or ".csv" or ".svg" or ".png"))
            throw new ArgumentException("成果导出支持 HTML、CSV、SVG 或 PNG。");
        RequireVacant(path);
        WriteFile(path, write, false);
        return path;
    }
}