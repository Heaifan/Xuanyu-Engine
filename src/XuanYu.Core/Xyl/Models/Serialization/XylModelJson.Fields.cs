using System.Text.Json;

namespace XuanYu.Core.Xyl;

public static partial class XylModelJson
{
    internal static void CheckObject(JsonElement item, string path, params string[] allowed)
    {
        if (item.ValueKind != JsonValueKind.Object)
            throw Invalid(path, "需要 JSON 对象。");
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in item.EnumerateObject())
        {
            string fieldPath = path + "." + field.Name;
            if (!allowed.Contains(field.Name, StringComparer.Ordinal))
                throw Invalid(fieldPath, "未知字段。");
            if (!names.Add(field.Name))
                throw Invalid(fieldPath, "重复字段。");
        }
    }

    internal static JsonElement RequireProperty(JsonElement item, string field, string path) =>
        item.TryGetProperty(field, out var value) ? value
            : throw Invalid(path + "." + field, "缺少必需字段。");

    internal static string ReadString(JsonElement item, string field, string path, bool optional = false)
    {
        if (!item.TryGetProperty(field, out var value))
        {
            if (optional) return string.Empty;
            throw Invalid(path + "." + field, "缺少必需字段。");
        }
        if (value.ValueKind != JsonValueKind.String)
            throw Invalid(path + "." + field, "需要 JSON 字符串。");
        return value.GetString()!;
    }

    internal static JsonException Invalid(string path, string message) =>
        new(message, path, null, null);
}