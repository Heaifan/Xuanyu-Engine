using Avalonia;
using Avalonia.Controls;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Encodings.Web;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private static readonly JsonSerializerOptions EntityDisplayJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static JsonObject? EntityCustomType(JsonObject root, JsonObject field) => field["type"] is JsonValue type
        ? root["types"]!.AsArray().OfType<JsonObject>().FirstOrDefault(n => XysResourceEdits.Id(n) == type.GetValue<string>()) : null;
    private static JsonNode? StructFieldValue(JsonObject value, JsonObject field) =>
        value.TryGetPropertyValue(XysResourceEdits.Id(field), out var entry) ? entry : field["default"];
    private static string EntityValueText(JsonObject root, JsonObject field, JsonNode? value)
    {
        var type = EntityCustomType(root, field);
        if (type?["fields"] is JsonArray fields && value is JsonObject data)
            return string.Join(" / ", fields.OfType<JsonObject>().Select(f => EntityValueText(root, f, StructFieldValue(data, f))));
        if (type?["members"] is JsonArray members && value is JsonValue v)
            return ResourceName(XysResourceEdits.Find(members, v.GetValue<string>()));
        string text = value is JsonValue scalar && scalar.TryGetValue<string>(out var str) ? str : value?.ToJsonString(EntityDisplayJson) ?? "null";
        return field["unit"]?.GetValue<string>() is { Length: > 0 } unit ? text + " " + unit : text;
    }
    private Control EntityValueEditor(JsonObject root, JsonObject field, JsonNode? value, Action<JsonNode?> apply)
    {
        if (EntityCustomType(root, field)?["fields"] is not JsonArray fields || value is not JsonObject data)
            return V2Input(root, field, value, apply);
        var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap };
        foreach (var child in fields.OfType<JsonObject>())
        {
            string id = XysResourceEdits.Id(child);
            var input = EntityValueEditor(root, child, StructFieldValue(data, child), updated =>
            {
                var copy = (JsonObject)data.DeepClone(); copy[id] = updated?.DeepClone(); apply(copy);
            });
            body.Children.Add(PropertyFormRow(ResourceName(child), input, 60, 12));
        }
        if (fields.Count == 0) body.Children.Add(Hint("此结构体尚未定义字段。"));
        return body;
    }
}