using System.Text.Json;
using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

public static class XyrMechanismJson
{
    public static string Serialize(XyrMechanismDefinition definition) =>
        JsonSerializer.Serialize(new
        {
            id = definition.Id,
            inputs = definition.Inputs.ToDictionary(pair => pair.Key,
                pair => pair.Value.IsBoolean ? (object)pair.Value.AsBoolean() : pair.Value.AsNumber(),
                StringComparer.Ordinal)
        }, new JsonSerializerOptions { WriteIndented = true });

    public static XyrMechanismDefinition Deserialize(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String)
            throw new JsonException("机制定义需要字符串 id。");
        return new XyrMechanismDefinition(id.GetString()!, ReadInputs(root));
    }

    private static Dictionary<string, XylValue> ReadInputs(JsonElement root)
    {
        var inputs = new Dictionary<string, XylValue>(StringComparer.Ordinal);
        if (!root.TryGetProperty("inputs", out var map)) return inputs;
        if (map.ValueKind != JsonValueKind.Object)
            throw new JsonException("机制 inputs 必须为 JSON 对象。");
        foreach (var item in map.EnumerateObject())
            inputs.Add(item.Name, ReadValue(item.Value));
        return inputs;
    }

    private static XylValue ReadValue(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Number => XylValue.FromNumber(value.GetDouble()),
        JsonValueKind.True => XylValue.FromBoolean(true),
        JsonValueKind.False => XylValue.FromBoolean(false),
        _ => throw new JsonException("机制输入仅支持有限数值和布尔值。")
    };
}