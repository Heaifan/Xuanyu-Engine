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
        CheckLinks(package, template, new HashSet<string>(StringComparer.Ordinal));
        foreach (var component in package.Components.Values)
            if (!ReferenceEquals(world.GetDynamicSchema(component.Schema.Id), component.Schema))
                throw new InvalidOperationException($"世界注册的组件定义不一致：{component.Schema.Id}");
    }

    private static void CheckLinks(XysPackage package, XysTemplate template, HashSet<string> visited)
    {
        if (!visited.Add(template.Id)) return;
        if (template.HasDeferredLinks)
            throw new InvalidOperationException($"模板 {template.Name} 含关系或绑定，待 XYS-03 接入后才能完整实例化。");
        foreach (var member in template.Members)
            CheckLinks(package, package.Templates[member.TemplateId], visited);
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
        {
            var child = package.Templates[member.TemplateId];
            for (int i = 0; i < member.Count; i++)
                Expand(package, world, child, member.Components, entity, member.Id, i, instances);
        }
    }
}