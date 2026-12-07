using System.Text.Json;

namespace XuanYu.Core.Xyl;

public static partial class XylModelJson
{
    internal static XylModelParameter ReadCompositeParameter(JsonElement item, string path) =>
        ReadParameter(item, path);

    internal static string WriteCompositeDocument<T>(T document) =>
        JsonSerializer.Serialize(document, WriteOptions);

    internal static object WriteParameter(XylModelParameter p) => new
    {
        name = p.Name,
        defaultValue = p.DefaultValue.IsBoolean
            ? (object)p.DefaultValue.AsBoolean() : p.DefaultValue.AsNumber(),
        unit = p.Unit,
        description = p.Description
    };
}