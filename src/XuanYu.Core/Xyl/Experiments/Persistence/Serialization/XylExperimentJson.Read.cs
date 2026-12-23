using System.Text.Json;
using static XuanYu.Core.Xyl.XylModelJson;

namespace XuanYu.Core.Xyl;

public static partial class XylExperimentJson
{
    private static XylExperimentObject ReadObject(JsonElement item, string path)
    {
        CheckObject(item, path, "id", "name", "description", "properties", "xysTemplateId");
        return new XylExperimentObject(ReadId(item, "id", path), ReadString(item, "name", path),
            ReadArray(item, "properties", ReadProperty, path), ReadString(item, "description", path, optional: true))
        { XysTemplateId = item.TryGetProperty("xysTemplateId", out _) ? ReadId(item, "xysTemplateId", path) : null };
    }

    private static XylExperimentProperty ReadProperty(JsonElement item, string path)
    {
        CheckObject(item, path, "id", "name", "value", "unit", "description");
        return new XylExperimentProperty(ReadId(item, "id", path), ReadString(item, "name", path),
            ReadValue(RequireProperty(item, "value", path), path + ".value"),
            ReadString(item, "unit", path, optional: true), ReadString(item, "description", path, optional: true));
    }

    private static XylParameterBinding ReadBinding(JsonElement item, string path)
    {
        CheckObject(item, path, "parameterName", "objectId", "propertyId");
        return new XylParameterBinding(ReadString(item, "parameterName", path),
            ReadId(item, "objectId", path), ReadId(item, "propertyId", path));
    }

    private static Guid ReadId(JsonElement item, string field, string path)
    {
        string value = ReadString(item, field, path);
        if (!Guid.TryParse(value, out var id) || id == Guid.Empty)
            throw Invalid(path + "." + field, "需要非空 GUID。");
        return id;
    }
}