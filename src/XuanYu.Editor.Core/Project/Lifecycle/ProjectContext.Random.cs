namespace XuanYu.Editor.Xya;

public sealed partial class ProjectContext
{
    public void SetSimulationSeed(ulong? seed)
    {
        var project = Current ?? throw new InvalidOperationException("请先打开项目。");
        if (project.Manifest.SimulationSeed == seed) return;
        UpdateManifest(project with { Manifest = project.Manifest with { SimulationSeed = seed } });
    }
}