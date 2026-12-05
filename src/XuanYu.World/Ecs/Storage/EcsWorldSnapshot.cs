namespace XuanYu.World.Ecs;

public sealed partial class EcsWorld
{
    // 调用期间源世界结构及组件值须保持稳定。
    public EcsWorld Clone()
    {
        var snapshot = new EcsWorld();
        foreach (var schema in _dynamicSchemas.Values)
            snapshot.RegisterDynamic(schema);
        foreach (Archetype source in _catalog.Tables)
        {
            if (source.Count == 0) continue;
            Archetype target = snapshot._catalog.AppendSnapshotSchema(source);
            for (int row = 0; row < source.Count; row++)
            {
                _registry.TryGetGuid(source.Entities[row], out Guid guid);
                EntityId id = snapshot.Create(guid, target);
                source.CopySharedTo(row, target, snapshot._locations[id.Index].Row);
            }
        }
        return snapshot;
    }

    internal sealed record RowSnapshot(Archetype Table, Archetype Values);

    internal RowSnapshot CaptureRow(EntityId id)
    {
        var location = Locate(id);
        var values = new Archetype(location.Table.Types.ToArray());
        values.Append(id);
        location.Table.CopySharedTo(location.Row, values, 0);
        return new(location.Table, values);
    }

    internal void RestoreRow(Guid guid, RowSnapshot snapshot)
    {
        // 历史快照仅在原世界存活期间使用；加载场景时清空历史。
        var id = Create(guid, snapshot.Table);
        snapshot.Values.CopySharedTo(0, snapshot.Table, Locate(id).Row);
    }
}