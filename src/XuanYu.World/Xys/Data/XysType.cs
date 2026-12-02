using System.Text.Json;
using XuanYu.World.Ecs;

namespace XuanYu.World.Xys;

public abstract class XysType
{
    public abstract Type ValueType { get; }
    public abstract object? Read(JsonElement value);
    public abstract object? Get(EcsWorld world, EntityId entity, string component, string field);
    internal abstract DynamicField CreateField(string id, object? value);
    internal abstract void Set(EcsWorld world, EntityId entity, string component, string field, object? value);
}

internal sealed class XysType<T>(Func<JsonElement, T> read) : XysType
{
    public override Type ValueType => typeof(T);
    public override object? Read(JsonElement value) => read(value);
    public override object? Get(EcsWorld world, EntityId entity, string component, string field) =>
        world.GetDynamic<T>(entity, component, field);
    internal override DynamicField CreateField(string id, object? value) => new DynamicField<T>(id, (T)value!);
    internal override void Set(EcsWorld world, EntityId entity, string component, string field, object? value) =>
        world.SetDynamic(entity, component, field, (T)value!);
}