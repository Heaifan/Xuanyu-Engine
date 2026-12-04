using System.Text.Json;
using XuanYu.World.Ecs;

namespace XuanYu.World.Xys;

internal static class XysSchemaDefinition
{
    internal static void Attach(JsonElement source, IReadOnlyDictionary<string, XysComponent> components)
    {
        var properties = Index(source.GetProperty("properties"));
        var types = Index(source.GetProperty("types"));
        foreach (var node in source.GetProperty("components").EnumerateArray())
        {
            string id = node.GetProperty("id").GetString()!;
            var fields = node.GetProperty("properties").EnumerateArray()
                .Select(p => properties[p.GetProperty("ref").GetString()!]).ToArray();
            var dependencies = new SortedDictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (var field in fields) VisitType(field.GetProperty("type"), types, dependencies);
            // 模板、成员覆盖和表现不属于组件定义；注册后的列默认值仍需一致。
            components[id].Schema.SourceDefinition = JsonSerializer.SerializeToElement(new
            { Component = node, Properties = fields, Types = dependencies });
        }
    }

    private static Dictionary<string, JsonElement> Index(JsonElement nodes) =>
        nodes.EnumerateArray().ToDictionary(n => n.GetProperty("id").GetString()!, StringComparer.Ordinal);

    private static void VisitType(JsonElement expression, Dictionary<string, JsonElement> types,
        SortedDictionary<string, JsonElement> dependencies)
    {
        if (expression.ValueKind == JsonValueKind.Object)
        {
            VisitType(expression.EnumerateObject().Single().Value, types, dependencies);
            return;
        }
        string id = expression.GetString()!;
        if (!types.TryGetValue(id, out var definition) || !dependencies.TryAdd(id, definition)) return;
        if (definition.GetProperty("kind").GetString() != "struct") return;
        foreach (var field in definition.GetProperty("fields").EnumerateArray())
            VisitType(field.GetProperty("type"), types, dependencies);
    }

    internal static bool Matches(DynamicComponentSchema? current, DynamicComponentSchema candidate) =>
        ReferenceEquals(current, candidate) ||
        (current?.SourceDefinition is JsonElement a && candidate.SourceDefinition is JsonElement b &&
            JsonElement.DeepEquals(a, b));
}