using System.Text.Json;
using XuanYu.World.Xys;

namespace XuanYu.World;

public sealed partial class WorldScene
{
    public XysSceneData? CaptureXys()
    {
        var schemas = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        var values = new Dictionary<Guid, Dictionary<string, Dictionary<string, JsonElement>>>();
        foreach (var schema in _ecs.DynamicSchemas)
        {
            var definition = schema.SourceDefinition ??
                throw new InvalidOperationException($"缺少 XYS 组件定义：{schema.Id}");
            schemas.Add(schema.Id, definition);
            var component = XysSceneData.ReadComponent(schema.Id, definition);
            foreach (Guid id in _names.Keys)
            {
                var handle = Require(id);
                if (!_ecs.HasDynamic(handle, schema.Id)) continue;
                if (!values.TryGetValue(id, out var entity))
                    values.Add(id, entity = new(StringComparer.Ordinal));
                entity.Add(schema.Id, component.Fields.Values.ToDictionary(f => f.Id,
                    f => XysSceneValueCodec.Encode(f.Type.Get(_ecs, handle, schema.Id, f.Id)), StringComparer.Ordinal));
            }
        }
        return schemas.Count == 0 ? null : new(schemas, values);
    }

    private void RestoreXys(XysSceneData data)
    {
        if (data.Schemas is null || data.Values is null)
            throw new InvalidDataException("XYS 场景快照缺少组件定义或实体数据。");
        var components = data.Schemas.ToDictionary(p => p.Key,
            p => XysSceneData.ReadComponent(p.Key, p.Value), StringComparer.Ordinal);
        foreach (var component in components.Values) _ecs.RegisterDynamic(component.Schema);
        foreach (var (id, entries) in data.Values)
        {
            var handle = Require(id);
            if (entries is null) throw new InvalidDataException($"XYS 实体数据为空：{id}");
            foreach (var (key, fields) in entries)
            {
                var component = components[key];
                if (fields is null || fields.Count != component.Fields.Count)
                    throw new InvalidDataException($"XYS 组件字段不完整：{key}");
                _ecs.AddDynamic(handle, key);
                foreach (var (fieldId, value) in fields)
                {
                    var field = component.Fields[fieldId];
                    field.Type.Set(_ecs, handle, key, fieldId, field.Type.Read(value));
                }
            }
        }
    }
}