namespace XuanYu.World;

public sealed partial class WorldScene
{
    public void RestoreRuntimeSnapshot(WorldScene snapshot)
    {
        var copy = snapshot.Clone();
        _ecs = copy._ecs;
        _names = copy._names;
        _organization = copy._organization;
    }
}