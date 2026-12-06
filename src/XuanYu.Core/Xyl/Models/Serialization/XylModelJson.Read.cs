using System.Text.Json;

namespace XuanYu.Core.Xyl;

public static partial class XylModelJson
{
    internal static T[] ReadArray<T>(JsonElement root, string field,
        Func<JsonElement, string, T> read, string parentPath = "$")
    {
        string path = parentPath + "." + field;
        JsonElement array = RequireProperty(root, field, parentPath);
        if (array.ValueKind != JsonValueKind.Array)
            throw Invalid(path, "需要 JSON 数组。");
        var items = new T[array.GetArrayLength()];
        int index = 0;
        foreach (var item in array.EnumerateArray())
        {
            items[index] = read(item, $"{path}[{index}]");
            index++;
        }
        return items;
    }

    private static XylModelParameter ReadParameter(JsonElement item, string path)
    {
        CheckObject(item, path, "name", "defaultValue", "unit", "description");
        string name = ReadString(item, "name", path);
        var value = ReadValue(RequireProperty(item, "defaultValue", path), path + ".defaultValue");
        return new XylModelParameter(name, value, ReadString(item, "unit", path, optional: true),
            ReadString(item, "description", path, optional: true));
    }

    private static XylModelOutput ReadOutput(JsonElement item, string path)
    {
        CheckObject(item, path, "name", "type", "expression", "unit", "description");
        string name = ReadString(item, "name", path);
        bool isBoolean = ReadString(item, "type", path) switch
        {
            "float64" => false,
            "boolean" => true,
            _ => throw Invalid(path + ".type", "输出类型必须为 float64 或 boolean。")
        };
        return new XylModelOutput(name, ReadString(item, "expression", path), isBoolean,
            ReadString(item, "unit", path, optional: true),
            ReadString(item, "description", path, optional: true));
    }

    internal static XylValue ReadValue(JsonElement value, string path) => value.ValueKind switch
    {
        JsonValueKind.True => XylValue.FromBoolean(true),
        JsonValueKind.False => XylValue.FromBoolean(false),
        JsonValueKind.Number when value.TryGetDouble(out double number) && double.IsFinite(number)
            => XylValue.FromNumber(number),
        _ => throw Invalid(path, "默认值必须为有限数值或布尔值。")
    };
}