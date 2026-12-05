using System.Text.Json;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectContext
{
    public void SetActiveScene(Guid id)
    {
        var project = Current ?? throw new InvalidOperationException("请先打开项目。");
        if (project.Manifest.ActiveSceneId == id) return;
        var updated = project with { Manifest = project.Manifest with { ActiveSceneId = id } };
        string temporary = Path.Combine(project.RootPath, $".{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(updated.Manifest, Options));
            File.Move(temporary, project.ManifestPath, overwrite: true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        Current = updated;
        Resources!.UpdateProjectManifest(updated);
    }
}