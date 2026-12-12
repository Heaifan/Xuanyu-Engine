namespace XuanYu.Editor.Xya;

public static class ProjectFileFormats
{
    public const string SceneExtension = ".xyscn";
    public const string LegacySceneExtension = ".xyscene";
    public const string LegacyManifestFileName = "project.xyproject";

    public static string CanonicalExtension(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".xyproject" => ".xyprj",
        LegacySceneExtension => SceneExtension,
        ".xylobj" => ProjectResources.XylObjectExtension,
        ".xylmodel" => ProjectResources.XylModelExtension,
        ".xylcomposite" => ProjectResources.XylCompositeModelExtension,
        ".xylexperiment" => ProjectResources.XylExperimentExtension,
        ".xyrworkflow" => ProjectResources.XyrWorkflowExtension,
        ".xyheight" => ".xyhgt",
        var extension => extension
    };

    public static string CanonicalName(string name)
    {
        string extension = CanonicalExtension(name);
        return extension != Path.GetExtension(name).ToLowerInvariant() ? Path.ChangeExtension(name, extension) : name;
    }

    public static bool IsManifestName(string name) =>
        name.Equals(ProjectContext.ManifestFileName, StringComparison.OrdinalIgnoreCase) ||
        name.Equals(LegacyManifestFileName, StringComparison.OrdinalIgnoreCase);

    public static string ManifestPath(string root)
    {
        string current = Path.Combine(root, ProjectContext.ManifestFileName);
        return ExistingExactPath(current) ?? FindManifestVariant(root, ProjectContext.ManifestFileName) ??
            ExistingExactPath(Path.Combine(root, LegacyManifestFileName)) ??
            FindManifestVariant(root, LegacyManifestFileName) ?? current;
    }

    internal static string? FindManifestVariant(string root, string name)
    {
        try
        {
            var matches = Directory.EnumerateFileSystemEntries(root)
                .Where(path => Path.GetFileName(path).Equals(name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            if (matches.Length > 1) throw new IOException($"项目清单存在大小写冲突：{name}");
            return matches.FirstOrDefault();
        }
        catch (DirectoryNotFoundException) { return null; }
    }

    private static string? ExistingExactPath(string path)
    {
        try { _ = File.GetAttributes(path); return path; }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return null; }
    }
}
