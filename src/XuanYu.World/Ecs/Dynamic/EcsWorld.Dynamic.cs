namespace XuanYu.World.Ecs;

public sealed partial class EcsWorld
{
    private readonly Dictionary<string, DynamicComponentSchema> _dynamicSchemas = new(StringComparer.Ordinal);
    internal IEnumerable<DynamicComponentSchema> DynamicSchemas => _dynamicSchemas.Values;

    public void RegisterDynamic(DynamicComponentSchema schema) => _dynamicSchemas.Add(schema.Id, schema);
    public DynamicComponentSchema GetDynamicSchema(string id) => _dynamicSchemas[id];
    internal bool TryGetDynamicSchema(string id, out DynamicComponentSchema? schema) =>
        _dynamicSchemas.TryGetValue(id, out schema);

    public bool HasDynamic(EntityId id, string component) => Locate(id).Table.Has(component);

    public bool AddDynamic(EntityId id, string component)
    {
        var source = Locate(id);
        var schema = _dynamicSchemas[component];
        if (source.Table.Has(component)) return false;
        Move(id, source, _catalog.Transition(source.Table, schema.ComponentType, true));
        return true;
    }

    public bool RemoveDynamic(EntityId id, string component)
    {
        var source = Locate(id);
        if (!source.Table.Has(component)) return false;
        var schema = _dynamicSchemas[component];
        Move(id, source, _catalog.Transition(source.Table, schema.ComponentType, false));
        return true;
    }

    public T GetDynamic<T>(EntityId id, string component, string field)
    {
        var location = Locate(id);
        return location.Table.GetDynamicColumn<T>(component, field)[location.Row];
    }

    public void SetDynamic<T>(EntityId id, string component, string field, T value)
    {
        var location = Locate(id);
        location.Table.GetDynamicColumn<T>(component, field)[location.Row] = value;
    }
}