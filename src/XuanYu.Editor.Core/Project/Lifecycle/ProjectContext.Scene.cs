using System.Text.Json;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectContext
{
    public void SetActiveScene(Guid id)
    {
        var project = Current ?? throw new InvalidOperationException("请先打开项目。");
        if (project.Manifest.ActiveSceneId == id) return;
        UpdateManifest(project with { Manifest = project.Manifest with { ActiveSceneId = id } });
    }

    public void SetXylWorkspace(XylWorkspaceState state)
    {
        var project = Current ?? throw new InvalidOperationException("请先打开项目。");
        if (JsonSerializer.Serialize(project.Manifest.XylWorkspace, Options) == JsonSerializer.Serialize(state, Options)) return;
        UpdateManifest(project with { Manifest = project.Manifest with { XylWorkspace = state } });
    }

    private void UpdateManifest(XyaProject updated)
    {
        WriteManifest(updated);
        Current = updated;
        Resources!.UpdateProjectManifest(updated);
    }

    private static void WriteManifest(XyaProject updated)
    {
        string temporary = Path.Combine(updated.RootPath, $".{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(updated.Manifest, Options));
            File.Move(temporary, updated.ManifestPath, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}