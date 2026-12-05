namespace XuanYu.World;

public sealed partial class WorldScene
{
    public bool HasXysComponent(Guid id, string component) =>
        _ecs.HasDynamic(Require(id), component);

    public IReadOnlyList<Guid> QueryXysEntities(params string[] requiredComponents)
    {
        var types = requiredComponents.Select(id => _ecs.GetDynamicSchema(id).ComponentType).ToArray();
        var result = new List<Guid>();
        foreach (var table in _ecs.Query(types))
        {
            foreach (var handle in table.Entities)
            {
                _ecs.TryGetGuid(handle, out Guid id);
                result.Add(id);
            }
        }
        return result;
    }
}