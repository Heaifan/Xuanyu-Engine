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
        string legacy = Path.Combine(root, LegacyManifestFileName);
        try { _ = File.GetAttributes(current); return current; }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            try { _ = File.GetAttributes(legacy); return legacy; }
            catch (Exception missing) when (missing is FileNotFoundException or DirectoryNotFoundException)
            { return current; }
        }
    }
}