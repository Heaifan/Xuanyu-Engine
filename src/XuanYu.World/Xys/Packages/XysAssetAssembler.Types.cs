using System.Text.Json.Nodes;

namespace XuanYu.World.Xys;

public sealed partial class XysAssetAssembler
{
    private void ConvertField(JsonObject field) => ConvertType(field, "type");

    private void ConvertType(JsonObject owner, string key)
    {
        if (owner[key] is JsonObject expression)
        {
            ConvertType(expression, expression.Single().Key);
            return;
        }
        string name = owner[key]!.GetValue<string>();
        if (XysPrimitiveTypes.Find(name) is null)
            owner[key] = Reference(owner[key], "valueType");
    }

    private void ConvertComponent(JsonObject node)
    {
        foreach (var field in node["properties"]!.AsArray())
            field!["ref"] = Reference(field["ref"], "property");
    }
    private void ConvertValue(JsonObject owner, string key, JsonNode type)
    {
        if (owner[key] is JsonNode value) owner[key] = TypedValue(value, type);
    }

    private JsonNode TypedValue(JsonNode value, JsonNode type)
    {
        if (type is JsonObject expression)
        {
            var item = expression.Single();
            if (item.Key == "optional") return TypedValue(value, item.Value!);
            if (value is JsonArray list)
                return new JsonArray(list.Select(v => v is null ? null : TypedValue(v, item.Value!)).ToArray());
            if (value is JsonObject map)
                return new JsonObject(map.Select(p => KeyValuePair.Create(p.Key, p.Value is null ? null : TypedValue(p.Value, item.Value!))));
            return value.DeepClone();
        }
        string name = type.GetValue<string>();
        if (name == "TemplateRef") return JsonValue.Create(Reference(value, "template"))!;
        if (!name.StartsWith("type.", StringComparison.Ordinal) || value is not JsonObject structure) return value.DeepClone();
        var result = structure.DeepClone().AsObject();
        if (Definition("valueType", name)["fields"] is JsonArray fields)
            foreach (var field in fields) ConvertValue(result, field!["id"]!.GetValue<string>(), field["type"]!);
        return result;
    }
}