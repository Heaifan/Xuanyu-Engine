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
        string graphics = EnsureStarterFolder(Project.RootPath, "Graphics");
        EnsureStarterFolder(graphics, "Elements"); EnsureStarterFolder(graphics, "Composites");
        string world = EnsureStarterFolder(Project.RootPath, "World");
        string terrain = EnsureStarterFolder(Project.RootPath, "Terrain");
        EnsureStarterFolder(Project.RootPath, "Entities"); EnsureStarterFolder(Project.RootPath, "Simulation");
        string scene = Path.Combine(world, StarterSceneName);
        string legacy = Path.ChangeExtension(scene, ProjectFileFormats.LegacySceneExtension);
        WriteStarterScene(!File.Exists(scene) && File.Exists(legacy) ? legacy : scene, Path.Combine(terrain, StarterTerrainName));
        foreach (var entry in plan) CopyLegacyGraphic(entry);
        RefreshCatalog();
        return plan.Count;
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