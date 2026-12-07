using System.Text.Json;
using static XuanYu.Core.Xyl.XylModelJson;

namespace XuanYu.Core.Xyl;

public static partial class XylMathModelJson
{
    private static XylModelParameter ReadInput(string name, JsonElement item, string path)
    {
        if (item.ValueKind != JsonValueKind.Object) return new(name, ReadValue(item, path));
        CheckObject(item, path, "value", "unit", "description");
        return new(name, ReadValue(RequireProperty(item, "value", path), path + ".value"),
            ReadString(item, "unit", path, optional: true),
            ReadString(item, "description", path, optional: true));
    }

    private static XylModelOutput ReadFormula(string name, JsonElement item, string path)
    {
        if (item.ValueKind == JsonValueKind.String)
            return new(name, RequireExpression(item.GetString()!, path));
        CheckObject(item, path, "expression", "type", "unit", "description");
        bool boolean = item.TryGetProperty("type", out _) && ReadFormulaType(item, path);
        return new(name, RequireExpression(ReadString(item, "expression", path), path + ".expression"),
            boolean, ReadString(item, "unit", path, optional: true),
            ReadString(item, "description", path, optional: true));
    }

    private static bool ReadFormulaType(JsonElement item, string path) =>
        ReadString(item, "type", path) switch
        {
            "float64" => false,
            "boolean" => true,
            _ => throw Invalid(path + ".type", "公式类型必须为 float64 或 boolean。")
        };

    private static string RequireExpression(string expression, string path) =>
        !string.IsNullOrWhiteSpace(expression) ? expression : throw Invalid(path, "公式不能为空。");

    private static KeyValuePair<string, Guid> ReadReference(string name, JsonElement item, string path)
    {
        if (item.ValueKind != JsonValueKind.String || !item.TryGetGuid(out Guid id) || id == Guid.Empty)
            throw Invalid(path, "模型引用需要非空资产 GUID。");
        return new(name, id);
    }
}