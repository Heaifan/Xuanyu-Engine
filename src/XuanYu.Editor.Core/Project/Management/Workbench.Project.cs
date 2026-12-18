using XuanYu.Editor.Preview.Persistence;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    public ProjectContext Project { get; } = new();
    public event Action? ProjectSceneChanged;
    public event Action? ProjectSceneStateChanged;
    public bool ProjectSceneDirty { get; private set; }
    private void MarkProjectSceneDirty()
    {
        if (ActiveSceneId is null || ProjectSceneDirty) return;
        ProjectSceneDirty = true;
        ProjectSceneStateChanged?.Invoke();
    }
    private void ClearProjectSceneDirty()
    {
        ProjectSceneDirty = false;
        ProjectSceneStateChanged?.Invoke();
    }
    public Guid? ActiveSceneId => Project.Current?.Manifest.ActiveSceneId;
    public string? ActiveScenePath => ActiveSceneId is Guid id && Project.Resources is { } resources &&
        resources.ReferenceReport.Identities.TryGetValue(id, out var paths) && paths.Count == 1 ? paths[0] : null;

    public XyaProject CreateProject(string root, string name, Action<ProjectResources> initialize)
    {
        RequireProjectEdit();
        Project.Create(root, name, initialize);
        return ActivateProjectScene();
    }

    public XyaProject OpenProject(string root)
    {
        RequireProjectEdit();
        Project.Open(root);
        return ActivateProjectScene();
    }

    private XyaProject ActivateProjectScene(string? targetPath = null)
    {
        var resources = Project.Resources!;
        try
        {
            Scene.BindProjectAssets(resources);
            resources.SceneAssetInUse = Scene.UsesManagedAsset;
            LoadProjectSceneCore(targetPath ?? resources.InitialScene());
            return Project.Current!;
        }
        catch
        {
            Scene.BindProjectAssets(null);
            Project.Close(); ClearProjectSceneDirty();
            throw;
        }
    }

    private void StartProjectSimulation()
    {
        RequireProjectEdit();
        _runMechanismTracks.Clear();
        try
        {
            if (Project.Resources is { } resources)
                foreach (Guid id in Project.Current!.Manifest.EnabledMechanismIds ?? [])
                {
                    var (steps, registry) = resources.LoadEnabledMechanism(id, out string path);
                    RegisterTimelineMechanism(path, id, steps, registry);
                }
            Simulation.Start(SimulationSeed);
        }
        catch
        {
            if (Simulation.IsRunning) Simulation.Stop();
            else Simulation.ClearRunWorkflows();
            _runMechanismTracks.Clear();
            throw;
        }
    }

    private void RequireProjectEdit()
    { if (IsSimulating) throw new InvalidOperationException("请先停止模拟。"); }

    private void NotifyProjectScene(ProjectResources resources)
    { resources.RefreshCatalog(); ClearProjectSceneDirty(); ProjectSceneChanged?.Invoke(); Changed?.Invoke(); }

    private void ResetProjectTerrainSource()
    {
        _geoPreview = null; _g07Import = null;
        TerrainSourceTile = null; TerrainSourcePath = null; TerrainMapPath = null;
        TerrainDemEntries = []; SelectedTerrainDem = null; SelectedTerrainDemSummary = null;
    }
}