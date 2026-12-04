using System.Numerics;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.World;

public sealed partial class WorldScene
{
    public XysInstantiation DeployXys(XysPackage package, string templateId, SpatialPosition position)
    {
        var definition = package.Templates[templateId];
        RegisterXysSchemas(package);
        var result = package.Instantiate(_ecs, definition.Id);
        var byHandle = result.Instances.ToDictionary(i => i.Entity);
        var names = _names.Values.ToHashSet(StringComparer.Ordinal);
        foreach (var instance in result.Instances)
        {
            string name = package.Templates[instance.TemplateId].Name;
            if (instance.Parent is EntityId parent)
            {
                var upper = byHandle[parent];
                name = package.Templates[upper.TemplateId].Members.First(m => m.Id == instance.SlotId).Name;
            }
            var entity = new WorldEntity(instance.Guid, UniqueXysName(name, names), true,
                Transform.FromSpatial(position, Quaternion.Identity, Vector3.One));
            AttachSceneComponents(entity, instance.Entity);
            if (instance.Parent is EntityId owner)
                SetOrganizationParent(instance.Guid, byHandle[owner].Guid);
        }
        return result;
    }

    private void RegisterXysSchemas(XysPackage package)
    {
        var missing = new List<DynamicComponentSchema>();
        foreach (var component in package.Components.Values)
        {
            var schema = component.Schema;
            if (!_ecs.TryGetDynamicSchema(schema.Id, out var current)) missing.Add(schema);
            else if (!XysSchemaDefinition.Matches(current, schema))
                throw new InvalidOperationException($"当前场景的组件定义不兼容：{schema.Id}。请恢复原组件定义或使用新场景。");
        }
        foreach (var schema in missing) _ecs.RegisterDynamic(schema);
    }

    private static string UniqueXysName(string name, HashSet<string> names)
    {
        if (names.Add(name)) return name;
        for (int i = 2; ; i++)
        {
            string candidate = $"{name}_{i:000}";
            if (names.Add(candidate)) return candidate;
        }
    }

    public T GetXysValue<T>(Guid id, string component, string field) =>
        _ecs.GetDynamic<T>(Require(id), component, field);

    public void SetXysValue<T>(Guid id, string component, string field, T value) =>
        _ecs.SetDynamic(Require(id), component, field, value);
}