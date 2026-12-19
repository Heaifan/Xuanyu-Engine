using XuanYu.Editor.Preview;
using XuanYu.Editor.Preview.Persistence;
using XuanYu.Editor.Preview.Terrain;
using XuanYu.World.Maps;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public const string StarterSceneName = "Default.xyscn";
    public const string StarterTerrainName = "Terrain_01.xymap";

    public int AppendStarterResources(string? libraryRoot)
    {
        List<LegacyGraphic> plan = libraryRoot is null ? [] : PlanLegacyGraphics(libraryRoot);
        string graphics = EnsureBoundStarterFolder("Graphics", FolderSystem.Xyv);
        EnsureStarterFolder(graphics, "Elements"); EnsureStarterFolder(graphics, "Composites");
        string world = EnsureStarterFolder(Project.RootPath, "World");
        string terrain = EnsureStarterFolder(Project.RootPath, "Terrain");
        EnsureBoundStarterFolder("Entities", FolderSystem.Xys);
        EnsureBoundStarterFolder("Simulation", FolderSystem.Xyr);
        EnsureBoundStarterFolder("Lab", FolderSystem.Xyl);
        string scene = Path.Combine(world, StarterSceneName);
        string legacy = Path.ChangeExtension(scene, ProjectFileFormats.LegacySceneExtension);
        WriteStarterScene(!File.Exists(scene) && File.Exists(legacy) ? legacy : scene, Path.Combine(terrain, StarterTerrainName));
        foreach (var entry in plan) CopyLegacyGraphic(entry);
        RefreshCatalog();
        return plan.Count;
    }

    internal void InitializeDefaultFolderBindings()
    {
        foreach (var (name, system) in new[] { ("Entities", FolderSystem.Xys), ("Graphics", FolderSystem.Xyv),
            ("Lab", FolderSystem.Xyl), ("Simulation", FolderSystem.Xyr) })
        {
            string path = EnsureStarterFolder(Project.RootPath, name);
            if (FolderBindingFile.Read(path) is null) FolderBindingFile.Write(path, system);
        }
    }

    private string EnsureBoundStarterFolder(string name, FolderSystem system)
    {
        bool exists = Directory.Exists(Path.Combine(Project.RootPath, name));
        string path = EnsureStarterFolder(Project.RootPath, name);
        if (!exists) FolderBindingFile.Write(path, system);
        return path;
    }

    private static string EnsureStarterFolder(string parent, string name)
    {
        string path = Path.Combine(parent, name);
        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        return ProjectResourcePaths.Existing(parent, path, true);
    }

    private void WriteStarterScene(string scenePath, string terrainPath)
    {
        bool sceneMissing = !File.Exists(scenePath), terrainMissing = !File.Exists(terrainPath);
        if (!sceneMissing && !terrainMissing) return;
        if (sceneMissing) RequireVacant(scenePath);
        if (terrainMissing) RequireVacant(terrainPath);
        var map = TerrainPreviewMap.CreateBlank();
        if (terrainMissing)
        {
            MapFile.Save(map, terrainPath); Register(terrainPath);
        }
        if (sceneMissing)
        {
            var session = new TerrainPreviewSession(map, new PreviewScene(Project.RootPath), centered: true);
            SceneFile.Save(session.Scene, scenePath); Register(scenePath);
        }
    }
}