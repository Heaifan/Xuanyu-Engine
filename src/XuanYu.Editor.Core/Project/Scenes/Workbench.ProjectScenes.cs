using XuanYu.Editor.Preview.Persistence;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    public event Action? BeforeProjectClose;
    public void OpenProjectScene(string path)
    {
        RequireProjectEdit();
        var target = ProjectContext.LocateScene(path);
        if (Project.Current is not { } current || Path.GetRelativePath(current.RootPath, target.Root) != ".")
        {
            CloseProject();
            Project.Open(target.Root);
            ActivateProjectScene(target.Path);
            Log.Write($"[XYA/项目] 场景自动绑定项目：{target.Root}");
        }
        else
        {
            var resources = Project.Resources!;
            string previous = resources.ResolveScene(ActiveSceneId!.Value);
            if (Path.GetRelativePath(previous, target.Path) != ".")
            {
                SaveProjectScene();
                LoadProjectSceneCore(target.Path, previous);
            }
        }
        SwitchTo(PageId.World);
    }
    private void LoadProjectSceneCore(string path, string? previous = null)
    {
        var resources = Project.Resources!;
        Guid id = resources.LoadScene(Scene, path);
        try { Project.SetActiveScene(id); }
        catch
        {
            if (previous is not null) resources.LoadScene(Scene, previous);
            else Scene.Restore(new SceneDocument(2, []));
            throw;
        }
        ResetProjectTerrainSource();
        NotifyProjectScene(resources);
        Log.Write($"[XYA/场景] 已加载：{path}");
    }
    public void SaveProjectScene()
    {
        RequireProjectEdit();
        var resources = Project.Resources ?? throw new InvalidOperationException("请先打开项目。");
        var id = ActiveSceneId ?? throw new InvalidOperationException("当前项目没有活动场景。");
        string path = resources.ResolveScene(id);
        resources.SaveScene(Scene, path, create: false);
        NotifyProjectScene(resources);
        Log.Write($"[XYA/场景] 已保存：{path}");
    }
    public void SaveProjectSceneAs(string path)
    {
        RequireProjectEdit();
        var resources = Project.Resources ?? throw new InvalidOperationException("请先打开项目。");
        Project.SetActiveScene(resources.SaveScene(Scene, path, create: true));
        NotifyProjectScene(resources);
        Log.Write($"[XYA/场景] 已另存：{path}");
    }
    public void CloseProject()
    {
        if (Project.Current is null) return;
        BeforeProjectClose?.Invoke();
        SaveProjectScene();
        Scene.Restore(new SceneDocument(2, []));
        ResetProjectTerrainSource();
        Project.Resources!.SceneAssetInUse = null;
        Scene.BindProjectAssets(null);
        Project.Close();
        ClearProjectSceneDirty();
        ProjectSceneChanged?.Invoke();
        SwitchTo(PageId.Project);
    }
}