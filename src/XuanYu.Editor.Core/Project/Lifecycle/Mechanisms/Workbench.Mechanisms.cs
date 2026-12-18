using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    public bool IsMechanismEnabled(string path) =>
        Project.Resources?.ReadIdentity(path) is Guid id &&
        Project.Current?.Manifest.EnabledMechanismIds?.Contains(id) == true;

    public void SetMechanismEnabled(string path, bool enabled)
    {
        RequireProjectEdit();
        var resources = Project.Resources ?? throw new InvalidOperationException("请先打开项目。");
        var ids = (Project.Current!.Manifest.EnabledMechanismIds ?? []).ToList();
        if (enabled)
        {
            var (id, _) = resources.OpenXyrWorkflow(path);
            if (!ids.Contains(id)) ids.Add(id);
        }
        else if (resources.ReadIdentity(path) is Guid id) ids.Remove(id);
        Project.SetEnabledMechanisms(ids);
        Log.Write($"[XYR/机制] {(enabled ? "启用" : "停用")}：{path}");
    }
}