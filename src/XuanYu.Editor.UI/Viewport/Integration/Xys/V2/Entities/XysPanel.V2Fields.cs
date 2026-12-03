using Avalonia.Controls;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private IReadOnlyList<EntityTreeNode> BuildV2Fields(XysComponentUse use)
    {
        string component = use.Component.Schema.Id; var root = Root;
        return use.Component.Fields.Values.Select(field =>
        {
            var (definition, inherited, value, overridden) = V2FieldValues(root, Template(root), null, component, field.Id);
            string label = field.Name + "   " + DisplayJson(value) + (overridden ? "  *" : "");
            return new EntityTreeNode(component + "/" + field.Id, label, "Types/data", () =>
            { _field = component; _v2Field = field.Id; RefreshInspector(Root); NavigateSource(); }, []);
        }).ToArray();
    }
    private static (JsonObject Definition, JsonNode? Inherited, JsonNode? Value, bool Overridden) V2FieldValues(
        JsonObject root, JsonObject template, JsonObject? member, string component, string field)
    {
        var definition = XysResourceEdits.Resource(root, "properties", field);
        var componentNode = XysResourceEdits.Resource(root, "components", component);
        var propertyUse = XysV2Edits.PropertyUse(componentNode, field);
        JsonNode? inherited = propertyUse.ContainsKey("default") ? propertyUse["default"] : definition["default"];
        var source = member is null ? template : XysResourceEdits.Resource(root, "templates", member["template"]!.GetValue<string>());
        var sourceUse = source["components"]!.AsArray().OfType<JsonObject>().FirstOrDefault(n => XysTemplateEdits.Ref(n) == component);
        var addedUse = (member?["overrides"]?["addComponents"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault(n => XysTemplateEdits.Ref(n) == component);
        var sourceValues = (addedUse ?? sourceUse)?["values"] as JsonObject;
        if (member is not null && sourceValues?.ContainsKey(field) == true) inherited = sourceValues[field];
        var overrides = member is null ? sourceValues : member["overrides"]?["values"]?[component] as JsonObject;
        bool overridden = overrides?.ContainsKey(field) == true;
        return (definition, inherited, overridden ? overrides![field] : inherited, overridden);
    }
    private void AddV2ValueRows(JsonObject root, JsonObject template, JsonObject? member, XysComponentUse use, StackPanel panel)
    {
        string component = use.Component.Schema.Id;
        foreach (var field in use.Component.Fields.Values)
        {
            if (member is null && _v2Field.Length > 0 && field.Id != _v2Field) continue;
            string id = field.Id;
            var (definition, inherited, value, overridden) = V2FieldValues(root, template, member, component, id);
            if (member is null && _v2Field.Length > 0)
            {
                panel.Children.Add(Property("属性", Hint(field.Name)));
                panel.Children.Add(Property("数据类型", Hint(DisplayJson(definition["type"]))));
                panel.Children.Add(Property("继承值", Hint(DisplayJson(inherited))));
            }
            var row = new Grid { ColumnDefinitions = new("*,Auto") };
            Place(row, V2Input(root, definition, value, v => SetTemplateValue(component, id, v, false, member is not null)), 0);
            if (overridden) Place(row, Command("↶", () => SetTemplateValue(component, id, null, true, member is not null), "恢复继承值"), 0, 1);
            panel.Children.Add(Property(field.Name + (overridden ? " *" : ""), row));
        }
    }
}