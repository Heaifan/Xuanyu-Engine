using XuanYu.World;
using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    public ZocViewState Zoc { get; } = new();
    private WorldScene ZocWorld => Simulation.RunningWorld ?? World;
    public bool ZocPage => CurrentId is PageId.World or PageId.Simulation;

    public ZocViewSnapshot ReadZoc() => Zoc.Read(ZocWorld, G07PreviewSource?.G07Origin);
    public int ZocSelectedSlot => Zoc.SelectedSlot(ZocWorld, Scene.SelectedId);

    public void ToggleZoc()
    {
        Zoc.SetEnabled(!Zoc.Enabled);
        Log.Write($"[E6/ZOC] 区域显示：{(Zoc.Enabled ? "开" : "关")}");
        Changed?.Invoke();
    }

    public void AssignSelectedZoc(bool second)
    {
        if (IsSimulating || Scene.Selected is not { } item) return;
        if (item.Mesh?.AssetId.StartsWith("terrain/", StringComparison.Ordinal) == true)
        {
            Log.Warn("[E6/ZOC] 请选中实体或组织，而不是地形网格。");
            return;
        }
        Guid? old = second ? Zoc.SecondRoot : Zoc.FirstRoot;
        Zoc.SetRoot(World, second, old == item.Id ? null : item.Id);
        Zoc.SetEnabled(true);
        Log.Write($"[E6/ZOC] {(second ? "B" : "A")} 槽：{(old == item.Id ? "清除" : item.Name)}");
        Changed?.Invoke();
    }

    public void ClearZocSlots()
    {
        if (IsSimulating) return;
        Zoc.SetRoot(World, false, null); Zoc.SetRoot(World, true, null);
        Changed?.Invoke();
    }

    public void SetZocStyle(ZocViewStyle style)
    {
        Zoc.SetStyle(style);
        Changed?.Invoke();
    }

    public void SetZocProfile(ZocProfile profile)
    {
        Zoc.SetProfile(profile);
        Changed?.Invoke();
    }
}