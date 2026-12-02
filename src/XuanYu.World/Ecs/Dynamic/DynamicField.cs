namespace XuanYu.World.Ecs;

public abstract class DynamicField
{
    public string Id { get; }
    public abstract Type ValueType { get; }

    private protected DynamicField(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
    }

    internal abstract IComponentColumn CreateColumn();
}

// 动态字段使用值类型或不可变引用值；世界克隆时不共享可变对象。
public sealed class DynamicField<T>(string id, T defaultValue) : DynamicField(id)
{
    public T DefaultValue { get; } = defaultValue;
    public override Type ValueType => typeof(T);
    internal override IComponentColumn CreateColumn() => new ComponentColumn<T>(DefaultValue);
}