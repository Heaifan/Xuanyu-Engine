using System.Text.Encodings.Web;
using System.Text.Json;
using static XuanYu.Core.Xyl.XylModelJson;

namespace XuanYu.Core.Xyl;

public static partial class XylExperimentJson
{
    public const string Version = "0.1.0";
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static XylExperimentDocument Deserialize(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        CheckObject(root, "$", "version", "name", "description", "objects", "model", "bindings");
        string version = ReadString(root, "version", "$");
        if (version != Version) throw Invalid("$.version", $"不支持的实验版本：{version}");
        var objects = new XylExperimentObjects();
        foreach (var item in ReadArray(root, "objects", ReadObject)) objects.Add(item);
        var model = XylModelJson.Deserialize(RequireProperty(root, "model", "$").GetRawText());
        return new XylExperimentDocument(ReadString(root, "name", "$"), objects, model,
            ReadArray(root, "bindings", ReadBinding), ReadString(root, "description", "$", optional: true));
    }

    public static string Serialize(XylExperimentDocument experiment)
    {
        using var model = JsonDocument.Parse(XylModelJson.Serialize(experiment.Model));
        var document = new
        {
            version = Version,
            name = experiment.Name,
            description = experiment.Description,
            objects = experiment.Objects.Objects.Select(item => new
            {
                id = item.Id,
                name = item.Name,
                description = item.Description,
                properties = item.Properties.Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    value = p.Value.IsBoolean ? (object)p.Value.AsBoolean() : p.Value.AsNumber(),
                    unit = p.Unit,
                    description = p.Description
                })
            }),
            model = model.RootElement,
            bindings = experiment.Bindings.Select(b => new
            {
                parameterName = b.ParameterName,
                objectId = b.ObjectId,
                propertyId = b.PropertyId
            })
        };
        return JsonSerializer.Serialize(document, WriteOptions);
    }
}