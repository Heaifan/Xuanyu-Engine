using XuanYu.World.Ecs;

namespace XuanYu.World.Xys;

internal static class XysInstantiator
{
    public static XysInstantiation Create(XysPackage package, EcsWorld world, XysTemplate template)
    {
        Validate(package, world, template);
        var instances = new List<XysInstance>((int)template.EntityCount);
        Expand(package, world, template, template.Components, null, null, 0, instances);
        return new XysInstantiation(instances);
    }

    private static void Validate(XysPackage package, EcsWorld world, XysTemplate template)
    {
        if (template.EntityCount > int.MaxValue - world.Count)
            throw new InvalidOperationException("展开实体数量超出当前 ECS 索引容量。");
        foreach (var component in package.Components.Values)
            if (!XysSchemaDefinition.Matches(world.GetDynamicSchema(component.Schema.Id), component.Schema))
                throw new InvalidOperationException($"世界注册的组件定义不一致：{component.Schema.Id}");
    }

    private static void Expand(XysPackage package, EcsWorld world, XysTemplate template,
        IReadOnlyList<XysComponentUse> components, EntityId? parent, string? slot, int index,
        List<XysInstance> instances)
    {
        Guid guid = Guid.NewGuid();
        EntityId entity = world.Create(guid);
        foreach (var use in components) use.Attach(world, entity);
        instances.Add(new(entity, guid, template.Id, parent, slot, index));
        foreach (var member in template.Members)
            Expand(package, world, package.Templates[member.TemplateId], member.Components, entity, member.Id, 0, instances);
    }
}