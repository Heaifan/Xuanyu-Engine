using System.Text.Json.Nodes;

namespace XuanYu.World.Xys;

public sealed partial class XysAssetAssembler
{
    private void ConvertTemplate(JsonObject node)
    {
        ConvertUses(node["components"]!.AsArray());
        if (node["members"] is not JsonArray members) return;
        foreach (var member in members)
        {
            member!["template"] = Reference(member["template"], "template");
            if (member["overrides"] is JsonObject overrides) ConvertOverrides(overrides);
        }
    }

    private void ConvertUses(JsonArray uses)
    {
        foreach (var use in uses)
        {
            use!["ref"] = Reference(use["ref"], "component");
            if (use["values"] is JsonObject values) use["values"] = ConvertKeys(values, "property");
        }
    }

    private void ConvertOverrides(JsonObject node)
    {
        if (node["addComponents"] is JsonArray added) ConvertUses(added);
        if (node["removeComponents"] is JsonArray removed)
            for (int i = 0; i < removed.Count; i++) removed[i] = Reference(removed[i], "component");
        if (node["values"] is not JsonObject values) return;
        var result = new JsonObject();
        foreach (var pair in values)
            result.Add(Reference(JsonValue.Create(pair.Key), "component"), ConvertKeys(pair.Value!.AsObject(), "property"));
        node["values"] = result;
    }

    private JsonObject ConvertKeys(JsonObject values, string kind)
    {
        var result = new JsonObject();
        foreach (var pair in values)
            result.Add(Reference(JsonValue.Create(pair.Key), kind), pair.Value?.DeepClone());
        return result;
    }
    private void ConvertAssetValues(string kind, JsonObject node)
    {
        if (kind == "property") ConvertValue(node, "default", node["type"]!);
        if (kind == "valueType" && node["fields"] is JsonArray fields)
            foreach (var field in fields) ConvertValue(field!.AsObject(), "default", field["type"]!);
        if (kind == "component")
            foreach (var field in node["properties"]!.AsArray())
                ConvertValue(field!.AsObject(), "default", Definition("property", field["ref"]!.GetValue<string>())["type"]!);
        if (kind != "template") return;
        ConvertUseValues(node["components"]!.AsArray());
        if (node["members"] is not JsonArray members) return;
        foreach (var member in members)
        {
            if (member!["overrides"] is not JsonObject overrides) continue;
            if (overrides["addComponents"] is JsonArray added) ConvertUseValues(added);
            if (overrides["values"] is JsonObject values)
                foreach (var pair in values) ConvertPropertyValues(pair.Value!.AsObject());
        }
    }

    private void ConvertUseValues(JsonArray uses)
    {
        foreach (var use in uses)
            if (use!["values"] is JsonObject values) ConvertPropertyValues(values);
    }

    private void ConvertPropertyValues(JsonObject values)
    {
        foreach (string key in values.Select(p => p.Key).ToArray())
            ConvertValue(values, key, Definition("property", key)["type"]!);
    }

}