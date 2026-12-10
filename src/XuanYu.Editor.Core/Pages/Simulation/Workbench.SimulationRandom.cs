namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    public ulong? SimulationSeed => Project.Current?.Manifest.SimulationSeed;

    public void SetSimulationSeed(ulong? seed)
    {
        RequireProjectEdit();
        Project.SetSimulationSeed(seed);
        Log.Write(seed is ulong value ? $"[XYR/随机] 项目固定种子：{value}" : "[XYR/随机] 项目使用自动种子");
        Changed?.Invoke();
    }
}