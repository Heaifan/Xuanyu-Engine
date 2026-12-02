using XuanYu.World.Ecs;

namespace XuanYu.World.Xys;

public sealed class XysComponentUse
{
    public XysComponent Component { get; }
    public IReadOnlyDictionary<string, object?> Values { get; }

    internal XysComponentUse(XysComponent component, IReadOnlyDictionary<string, object?> values)
    {
        Component = component;
        Values = values;
    }

    internal void Attach(EcsWorld world, EntityId entity)
    {
        string id = Component.Schema.Id;
        if (!world.AddDynamic(entity, id)) throw new InvalidOperationException($"组件已经存在：{id}");
        foreach (var pair in Values)
            Component.Fields[pair.Key].Type.Set(world, entity, id, pair.Key, pair.Value);
    }
}