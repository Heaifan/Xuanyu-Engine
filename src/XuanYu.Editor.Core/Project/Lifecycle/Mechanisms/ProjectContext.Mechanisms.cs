namespace XuanYu.Editor.Xya;

public sealed partial class ProjectContext
{
    public void SetEnabledMechanisms(IEnumerable<Guid> ids)
    {
        var project = Current ?? throw new InvalidOperationException("请先打开项目。");
        var enabled = ids.Distinct().ToArray();
        if (enabled.Any(id => id == Guid.Empty)) throw new ArgumentException("机制标识不能为空。");
        if ((project.Manifest.EnabledMechanismIds ?? []).SequenceEqual(enabled)) return;
        UpdateManifest(project with { Manifest = project.Manifest with { EnabledMechanismIds = enabled } });
    }
}