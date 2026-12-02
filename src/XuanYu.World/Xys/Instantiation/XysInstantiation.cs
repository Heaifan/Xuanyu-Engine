using XuanYu.World.Ecs;

namespace XuanYu.World.Xys;

public sealed record XysInstance(EntityId Entity, Guid Guid, string TemplateId,
    EntityId? Parent, string? SlotId, int SlotIndex);

public sealed class XysInstantiation
{
    public IReadOnlyList<XysInstance> Instances { get; }
    public EntityId Root => Instances[0].Entity;

    internal XysInstantiation(List<XysInstance> instances) => Instances = instances.AsReadOnly();
}