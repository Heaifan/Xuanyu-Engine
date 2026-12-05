using XuanYu.World.Ecs;

namespace XuanYu.World;

public sealed partial class WorldScene
{
    public sealed class EntitySnapshot
    {
        internal EcsWorld Owner { get; }
        internal EcsWorld.RowSnapshot Row { get; }
        internal EntitySnapshot(EcsWorld owner, EcsWorld.RowSnapshot row)
        { Owner = owner; Row = row; }
    }

    public EntitySnapshot CaptureEntity(Guid id) => new(_ecs, _ecs.CaptureRow(Require(id)));

    public void RestoreEntity(Guid id, string name, EntitySnapshot snapshot)
    {
        if (!ReferenceEquals(snapshot.Owner, _ecs))
            throw new InvalidOperationException("实体快照不属于当前世界。");
        _ecs.RestoreRow(id, snapshot.Row);
        _names.Add(id, name);
    }

    public void RestoreEntityName(Guid id, string name)
    {
        Require(id);
        // 历史恢复原显示名称，即使后续创建的独立实例已使用同名。
        _names[id] = name;
    }
}