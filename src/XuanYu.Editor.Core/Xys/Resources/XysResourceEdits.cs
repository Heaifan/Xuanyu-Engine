using System.Text.Json.Nodes;

namespace XuanYu.Editor.Xys;

public static class XysResourceEdits
{
    public static IReadOnlyList<string> Sections { get; } = Array.AsReadOnly(new[]
        { "types", "properties", "components", "templates" });
    public static string Id(JsonNode node) => node["id"]!.GetValue<string>();
    public static JsonObject Find(JsonArray list, string id) => list.OfType<JsonObject>().Single(n => Id(n) == id);
    public static JsonObject Resource(JsonObject root, string section, string id) => Find(root[section]!.AsArray(), id);
    public static string NewId(string prefix = "") => prefix + "r" + Guid.NewGuid().ToString("N");

    public static JsonObject Create(string section, string name, string kind = "enum")
    {
        var node = new JsonObject { ["id"] = NewId(section switch
        { "types" => "type.", "components" => "cmp.", "templates" => "tpl.", _ => throw new ArgumentException("未知资源类别。", nameof(section)) }), ["name"] = name };
        if (section == "components") node["properties"] = new JsonArray();
        if (section == "templates") node["components"] = new JsonArray();
        if (section == "types")
        {
            node["kind"] = kind;
            node[kind == "enum" ? "members" : "fields"] = new JsonArray();
        }
        return node;
    }

    public static JsonObject NewField() => new()
    { ["id"] = NewId(), ["name"] = "新字段", ["type"] = "Float64", ["default"] = 0 };
    public static JsonObject NewMember(JsonArray list)
    {
        var values = list.Select(n => n!["value"]!.GetValue<int>()).ToHashSet();
        int value = 0; while (values.Contains(value)) value++;
        return new() { ["id"] = NewId(), ["name"] = "新成员", ["value"] = value };
    }

    public static void Replace(JsonArray list, string id, JsonObject value) =>
        list[list.IndexOf(Find(list, id))] = value.DeepClone();
    public static void Remove(JsonArray list, string id) => list.Remove(Find(list, id));
    public static void Move(JsonArray list, string id, int delta)
    {
        var node = Find(list, id); int from = list.IndexOf(node);
        int to = Math.Clamp(from + delta, 0, list.Count - 1);
        if (from == to) return;
        list.RemoveAt(from); list.Insert(to, node);
    }
    public static JsonObject Copy(JsonObject node, string prefix = "")
    {
        var copy = (JsonObject)node.DeepClone();
        copy["id"] = NewId(prefix); copy["name"] = node["name"]!.GetValue<string>() + " 副本";
        return copy;
    }
}