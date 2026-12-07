using System.Text.Json;
using static XuanYu.Core.Xyl.XylModelJson;

namespace XuanYu.Core.Xyl;

public static partial class XylCompositeJson
{
    private static XylCompositeStep ReadStep(JsonElement item, string path)
    {
        CheckObject(item, path, "id", "modelId", "name", "bindings");
        return new XylCompositeStep(ReadId(item, "id", path), ReadId(item, "modelId", path),
            ReadString(item, "name", path), ReadArray(item, "bindings", ReadBinding, path));
    }

    private static XylCompositeBinding ReadBinding(JsonElement item, string path)
    {
        CheckObject(item, path, "parameterName", "source");
        return new XylCompositeBinding(ReadString(item, "parameterName", path),
            ReadSource(RequireProperty(item, "source", path), path + ".source"));
    }

    private static XylCompositeOutput ReadOutput(JsonElement item, string path)
    {
        CheckObject(item, path, "name", "source", "unit", "description");
        return new XylCompositeOutput(ReadString(item, "name", path),
            ReadSource(RequireProperty(item, "source", path), path + ".source"),
            ReadString(item, "unit", path, optional: true), ReadString(item, "description", path, optional: true));
    }

    private static XylCompositeSource ReadSource(JsonElement item, string path)
    {
        CheckObject(item, path, "stepId", "name");
        var field = RequireProperty(item, "stepId", path);
        Guid? id = field.ValueKind == JsonValueKind.Null ? null : ReadId(item, "stepId", path);
        return new XylCompositeSource(id, ReadString(item, "name", path));
    }

    private static Guid ReadId(JsonElement item, string field, string path)
    {
        if (!Guid.TryParse(ReadString(item, field, path), out var id) || id == Guid.Empty)
            throw Invalid(path + "." + field, "需要非空 GUID。");
        return id;
    }
}