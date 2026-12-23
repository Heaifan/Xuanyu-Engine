using System.Text.Json;
using static XuanYu.Core.Xyl.XylModelJson;

namespace XuanYu.Core.Xyl;

public static partial class XylExperimentJson
{
    public static string SerializeObjects(XylExperimentObjects objects) =>
        JsonSerializer.Serialize(new { objects = objects.Objects.Select(WriteObject) }, WriteOptions);

    public static string SerializeObject(XylExperimentObject item) =>
        JsonSerializer.Serialize(WriteObject(item), WriteOptions);

    public static XylExperimentObject DeserializeObject(string json)
    {
        using var document = JsonDocument.Parse(json);
        var objects = new XylExperimentObjects();
        objects.Add(ReadObject(document.RootElement, "$"));
        return objects.Objects.Single();
    }

    public static XylExperimentObjects ApplyObjectSource(string json, XylExperimentObjects current)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("objects", out _))
        {
            CheckObject(root, "$", "objects");
            return ReadObjects(root);
        }
        var item = ReadObject(root, "$");
        if (current.Objects.Any(o => o.Id == item.Id)) current.Replace(item);
        else current.Add(item);
        return current;
    }

    private static XylExperimentObjects ReadObjects(JsonElement root)
    {
        var objects = new XylExperimentObjects();
        foreach (var item in ReadArray(root, "objects", ReadObject)) objects.Add(item);
        return objects;
    }

    private static object WriteObject(XylExperimentObject item)
    {
        var fields = new Dictionary<string, object?>
        {
            ["id"] = item.Id, ["name"] = item.Name, ["description"] = item.Description,
            ["properties"] = item.Properties.Select(p => new
        {
            id = p.Id,
            name = p.Name,
            value = p.Value.IsBoolean ? (object)p.Value.AsBoolean() : p.Value.AsNumber(),
            unit = p.Unit,
            description = p.Description
            })
        };
        if (item.XysTemplateId is Guid id) fields.Add("xysTemplateId", id);
        return fields;
    }
}