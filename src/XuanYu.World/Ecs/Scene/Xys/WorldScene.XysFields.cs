using XuanYu.World.Xys;

namespace XuanYu.World;

public sealed partial class WorldScene
{
    public IReadOnlyList<XysComponent> GetXysComponents(Guid id)
    {
        var handle = Require(id);
        return _ecs.DynamicSchemas
            .Where(schema => schema.SourceDefinition.HasValue && _ecs.HasDynamic(handle, schema.Id))
            .Select(schema => XysSceneData.ReadComponent(schema.Id, schema.SourceDefinition!.Value))
            .ToArray();
    }

    public object? ReadXysField(Guid id, XysComponent component, XysField field) =>
        field.Type.Get(_ecs, Require(id), component.Schema.Id, field.Id);

    public void WriteXysField(Guid id, XysComponent component, XysField field, object? value) =>
        field.Type.Set(_ecs, Require(id), component.Schema.Id, field.Id, value);
}