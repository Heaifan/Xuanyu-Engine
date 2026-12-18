using System.Collections.ObjectModel;
using System.Text.Json;
using static XuanYu.Core.Xyl.XylModelJson;

namespace XuanYu.Core.Xyl;

public static partial class XylMathModelJson
{
    public static XylMathModelDefinition Deserialize(string json)
    {
        using var document = JsonDocument.Parse(json);
        return ReadDefinition(document.RootElement);
    }

    public static XylMathModelDefinition? ReadIfUnified(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        // 旧版基础模型有 version 和 parameters；新模型没有版本字段。
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("version", out _) &&
            !root.TryGetProperty("inputs", out _) && !root.TryGetProperty("formulas", out _) &&
            !root.TryGetProperty("references", out _)) return null;
        return ReadDefinition(root);
    }

    private static XylMathModelDefinition ReadDefinition(JsonElement root)
    {
        CheckObject(root, "$", "name", "description", "inputs", "formulas", "outputs", "references");
        string name = ReadString(root, "name", "$");
        if (string.IsNullOrWhiteSpace(name)) throw Invalid("$.name", "模型名称不能为空。");
        var symbols = new HashSet<string>(StringComparer.Ordinal);
        var inputs = ReadMap(root, "inputs", symbols, ReadInput);
        var formulas = ReadMap(root, "formulas", symbols, ReadFormula);
        var outputs = ReadArray(root, "outputs", ReadOutputName);
        ValidateOutputs(outputs, symbols);
        var aliases = new HashSet<string>(StringComparer.Ordinal);
        var references = root.TryGetProperty("references", out _)
            ? ReadMap(root, "references", aliases, ReadReference)
            : Array.Empty<KeyValuePair<string, Guid>>();
        return new(name, Array.AsReadOnly(inputs), Array.AsReadOnly(formulas),
            Array.AsReadOnly(outputs), new ReadOnlyDictionary<string, Guid>(references.ToDictionary(
                r => r.Key, r => r.Value, StringComparer.Ordinal)),
            ReadString(root, "description", "$", optional: true));
    }

    private static T[] ReadMap<T>(JsonElement root, string field, HashSet<string> names,
        Func<string, JsonElement, string, T> read)
    {
        var map = RequireProperty(root, field, "$");
        string path = "$." + field;
        if (map.ValueKind != JsonValueKind.Object) throw Invalid(path, "需要 JSON 对象。");
        var items = new List<T>();
        foreach (var item in map.EnumerateObject())
        {
            string itemPath = path + "." + item.Name;
            try { XylModelContract.RegisterName(item.Name, names); }
            catch (XylModelException error) { throw Invalid(itemPath, error.Message); }
            items.Add(read(item.Name, item.Value, itemPath));
        }
        return items.ToArray();
    }

    private static string ReadOutputName(JsonElement item, string path) =>
        item.ValueKind == JsonValueKind.String ? item.GetString()! :
            throw Invalid(path, "输出需要变量名称。");

    private static void ValidateOutputs(string[] outputs, HashSet<string> symbols)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < outputs.Length; i++)
        {
            string path = $"$.outputs[{i}]";
            if (!symbols.Contains(outputs[i])) throw Invalid(path, "输出引用了未声明的变量。");
            if (!seen.Add(outputs[i])) throw Invalid(path, "重复的输出变量。");
        }
    }
}