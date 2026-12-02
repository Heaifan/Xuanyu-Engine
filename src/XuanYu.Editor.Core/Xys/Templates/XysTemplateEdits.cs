using System.Text.Json.Nodes;

namespace XuanYu.Editor.Xys;

public static class XysTemplateEdits
{
    public static JsonArray Array(JsonObject owner, string key)
    {
        if (owner[key] is not JsonArray array) owner[key] = array = new JsonArray();
        return array;
    }
    public static JsonObject Object(JsonObject owner, string key)
    {
        if (owner[key] is not JsonObject value) owner[key] = value = new JsonObject();
        return value;
    }
    public static string Ref(JsonNode node) => node["ref"]!.GetValue<string>();
    public static JsonObject Use(JsonArray array, string component) => array.OfType<JsonObject>().Single(n => Ref(n) == component);
    public static void Attach(JsonObject template, string component) => Array(template, "components").Add(new JsonObject { ["ref"] = component });
    public static void SetValue(JsonObject template, string component, string field, JsonNode? value, bool reset)
    {
        var use = Use(template["components"]!.AsArray(), component);
        var values = Object(use, "values");
        if (reset) values.Remove(field); else values[field] = value?.DeepClone();
    }
    public static JsonObject AddMember(JsonObject template, string source, string name, int count)
    {
        var node = new JsonObject { ["id"] = XysResourceEdits.NewId(), ["name"] = name, ["template"] = source, ["count"] = count };
        Array(template, "members").Add(node); return node;
    }
    public static void SetMemberValue(JsonObject member, string component, string field, JsonNode? value, bool reset)
    {
        var values = Object(Object(Object(member, "overrides"), "values"), component);
        if (reset) values.Remove(field); else values[field] = value?.DeepClone();
    }
    public static void ChangeMemberComponent(JsonObject member, string component, bool inherited, bool add)
    {
        var overrides = Object(member, "overrides");
        var additions = Array(overrides, "addComponents"); var removals = Array(overrides, "removeComponents");
        if (inherited)
        {
            if (add) removals.Remove(removals.Single(n => n!.GetValue<string>() == component));
            else removals.Add(JsonValue.Create(component));
        }
        else if (add) additions.Add(new JsonObject { ["ref"] = component });
        else additions.Remove(Use(additions, component));
        if (!add && overrides["values"] is JsonObject values) values.Remove(component);
    }
}