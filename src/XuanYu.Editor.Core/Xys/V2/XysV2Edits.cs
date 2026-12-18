using System.Text.Json.Nodes;

namespace XuanYu.Editor.Xys;

public static class XysV2Edits
{
    public static JsonObject NewProperty()
    {
        var node = XysResourceEdits.NewField();
        node["id"] = XysResourceEdits.NewId("property.");
        node["name"] = "新属性";
        return node;
    }
    public static JsonObject NewComponent(string name) => new()
    { ["id"] = XysResourceEdits.NewId("cmp."), ["name"] = name, ["properties"] = new JsonArray() };
    public static JsonObject AddProperty(JsonObject component, string property)
    {
        var reference = new JsonObject { ["ref"] = property };
        component["properties"]!.AsArray().Add(reference); return reference;
    }
    public static void CreateAndAttachComponent(JsonObject root, string templateId, JsonObject component)
    {
        var template = XysResourceEdits.Resource(root, "templates", templateId);
        root["components"]!.AsArray().Add(component.DeepClone());
        XysTemplateEdits.Attach(template, XysResourceEdits.Id(component));
    }
    public static void CreateAndAttachProperty(JsonObject root, string componentId, JsonObject property)
    {
        var component = XysResourceEdits.Resource(root, "components", componentId);
        root["properties"]!.AsArray().Add(property.DeepClone());
        AddProperty(component, XysResourceEdits.Id(property));
    }
    public static JsonObject PropertyUse(JsonObject component, string property) =>
        XysTemplateEdits.Use(component["properties"]!.AsArray(), property);
    public static void SetPropertyDefault(JsonObject component, string property, JsonNode? value, bool reset)
    {
        var use = PropertyUse(component, property);
        if (reset) use.Remove("default"); else use["default"] = value?.DeepClone();
    }
    public static void MoveProperty(JsonObject component, string property, int delta)
    {
        var list = component["properties"]!.AsArray(); var item = PropertyUse(component, property);
        int from = list.IndexOf(item), to = Math.Clamp(from + delta, 0, list.Count - 1);
        if (from != to) { list.RemoveAt(from); list.Insert(to, item); }
    }
    public static string AddMembers(JsonObject template, string source, string name, int count)
    {
        if (count < 1) throw new InvalidDataException("成员数量必须为正整数。");
        var members = XysTemplateEdits.Array(template, "members");
        string id = "";
        for (int i = 0; i < count; i++)
        {
            var node = new JsonObject { ["id"] = XysResourceEdits.NewId(), ["template"] = source,
                ["name"] = count == 1 ? name : $"{name} {i + 1:D2}" };
            members.Add(node); id = XysResourceEdits.Id(node);
        }
        return id;
    }
}