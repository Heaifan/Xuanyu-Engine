namespace XuanYu.World.Ecs;

public sealed class ComponentType
{
    private readonly Func<IComponentColumn> _create;
    public Type ValueType { get; }
    public string? DynamicId { get; }
    internal object Key => DynamicId is string id ? id : ValueType;

    private ComponentType(Type valueType, Func<IComponentColumn> create, string? dynamicId = null)
    {
        ValueType = valueType;
        _create = create;
        DynamicId = dynamicId;
    }

    public static ComponentType Of<T>() where T : unmanaged => StaticType<T>.Value;

    private static class StaticType<T> where T : unmanaged
    {
        internal static readonly ComponentType Value = new(typeof(T), static () => new ComponentColumn<T>());
    }

    internal static ComponentType Of(DynamicComponentSchema schema) =>
        new(typeof(DynamicComponentSchema), () => new DynamicComponentColumn(schema), schema.Id);

    internal IComponentColumn CreateColumn() => _create();
}