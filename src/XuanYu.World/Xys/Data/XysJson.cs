using System.Text.Json;
using System.Text.RegularExpressions;

namespace XuanYu.World.Xys;

internal static class XysJson
{
    public static void Shape(JsonElement node, string allowed, string required = "")
    {
        if (node.ValueKind != JsonValueKind.Object) throw new InvalidDataException("需要 JSON 对象。");
        var names = new HashSet<string>(StringComparer.Ordinal);
        string[] keys = allowed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var p in node.EnumerateObject())
            if (!names.Add(p.Name) || !keys.Contains(p.Name, StringComparer.Ordinal))
                throw new InvalidDataException($"重复或未知字段：{p.Name}");
        foreach (string key in required.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            if (!names.Contains(key)) throw new InvalidDataException($"缺少字段：{key}");
        if (node.TryGetProperty("description", out var description)) _ = Text(description);
    }

    public static string Text(JsonElement node) => node.GetString() is { } text
        ? text : throw new InvalidDataException("需要非空 JSON 字符串。");

    public static string Name(JsonElement node)
    {
        string name = Text(node);
        return !string.IsNullOrWhiteSpace(name) ? name : throw new InvalidDataException("名称不能为空。");
    }

    public static string Id(JsonElement node, string prefix = "")
    {
        string value = Text(node);
        if (!value.StartsWith(prefix, StringComparison.Ordinal) ||
            !Regex.IsMatch(value[prefix.Length..], @"\A[A-Za-z][A-Za-z0-9_.-]*\z"))
            throw new InvalidDataException($"非法资源 ID：{value}");
        return value;
    }

    public static IEnumerable<JsonElement> Array(JsonElement node) => node.EnumerateArray().ToArray();

    public static IEnumerable<JsonElement> OptionalArray(JsonElement node, string name) =>
        node.TryGetProperty(name, out var value) ? Array(value) : [];

    public static IEnumerable<JsonProperty> Properties(JsonElement node)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in node.EnumerateObject())
        {
            if (!names.Add(property.Name)) throw new InvalidDataException($"重复键：{property.Name}");
            yield return property;
        }
    }
}