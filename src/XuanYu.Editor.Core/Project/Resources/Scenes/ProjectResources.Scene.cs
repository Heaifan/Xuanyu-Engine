using XuanYu.Editor.Preview;
using XuanYu.Editor.Preview.Persistence;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    internal Func<Guid, bool>? SceneAssetInUse { get; set; }

    public string ResolveScene(Guid id)
    {
        RefreshCatalog();
        return RequireScene(ReferenceReport.Find(id) ?? throw new InvalidDataException($"场景资源已丢失：{id:D}"));
    }

    public string InitialScene()
    {
        if (Project.Manifest.ActiveSceneId is Guid id) return ResolveScene(id);
        string starter = Path.Combine(Project.RootPath, "World", StarterSceneName);
        if (File.Exists(starter)) return RequireScene(starter);
        string legacy = Path.ChangeExtension(starter, ProjectFileFormats.LegacySceneExtension);
        if (File.Exists(legacy)) return RequireScene(legacy);
        var existing = RefreshCatalog().Descendants().FirstOrDefault(n => n.Kind == ProjectResourceKind.Scene);
        if (existing is not null) return existing.Path;
        AppendStarterResources(null);
        return starter;
    }

    public Guid LoadScene(PreviewScene scene, string path)
    {
        string file = RequireScene(path);
        Guid id = Register(file);
        SceneFile.Load(scene, file);
        return id;
    }

    public Guid SaveScene(PreviewScene scene, string path, bool create)
    {
        string full = Path.GetFullPath(create ? ProjectFileFormats.CanonicalName(path) : path, Project.RootPath);
        string file = create ? Destination(Path.GetDirectoryName(full)!, Path.GetFileName(full)) : RequireScene(full);
        RequireSceneExtension(file);
        if (create) RequireVacant(file);
        string temp = Path.Combine(Path.GetDirectoryName(file)!, $".{Guid.NewGuid():N}.tmp");
        try
        {
            SceneFile.Save(scene, temp);
            File.Move(temp, file, overwrite: !create);
            try { return Register(file); }
            catch { if (create) File.Delete(file); throw; }
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    internal string ValidateScenePath(string path) => RequireScene(path);

    private string RequireScene(string path)
    {
        string file = ResourcePath(path);
        RequireSceneExtension(file);
        return file;
    }

    private static void RequireSceneExtension(string path)
    {
        if (ProjectFileFormats.CanonicalExtension(path) != ProjectFileFormats.SceneExtension)
            throw new ArgumentException("请选择 .xyscn 场景资源。");
    }
}