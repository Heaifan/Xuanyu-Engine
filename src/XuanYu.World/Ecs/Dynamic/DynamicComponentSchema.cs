using System.Text.Json;

namespace XuanYu.World.Ecs;

public sealed class DynamicComponentSchema
{
    public string Id { get; }
    public IReadOnlyList<DynamicField> Fields { get; }
    public ComponentType ComponentType { get; }
    internal JsonElement? SourceDefinition { get; set; }

    public DynamicComponentSchema(string id, IEnumerable<DynamicField> fields)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        Id = id;
        DynamicField[] values = fields.ToArray();
        if (values.Select(f => f.Id).Distinct(StringComparer.Ordinal).Count() != values.Length)
            throw new ArgumentException("动态组件字段 ID 重复。", nameof(fields));
        Fields = Array.AsReadOnly(values);
        ComponentType = global::XuanYu.World.Ecs.ComponentType.Of(this);
    }
}