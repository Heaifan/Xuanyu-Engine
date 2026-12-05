using System.Text.Encodings.Web;
using System.Text.Json;

namespace XuanYu.Core.Xyl;

public static partial class XylModelJson
{
    public const string Version = "0.1.0";
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        // 模型源码用于本地 JSON 编辑，不嵌入 HTML。
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static XylCompiledModel Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        CheckObject(root, "$", "version", "name", "description", "parameters", "outputs");
        string version = ReadString(root, "version", "$");
        if (version != Version)
            throw Invalid("$.version", $"不支持的 XYL 模型版本：{version}");
        var definition = new XylModelDefinition(ReadString(root, "name", "$"),
            ReadArray(root, "parameters", ReadParameter), ReadArray(root, "outputs", ReadOutput),
            ReadString(root, "description", "$", optional: true));
        return XylCompiledModel.Compile(definition);
    }

    public static string Serialize(XylCompiledModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        var definition = model.Definition;
        var document = new
        {
            version = Version,
            name = definition.Name,
            description = definition.Description,
            parameters = definition.Parameters.Select(p => new
            {
                name = p.Name,
                defaultValue = p.DefaultValue.IsBoolean
                    ? (object)p.DefaultValue.AsBoolean() : p.DefaultValue.AsNumber(),
                unit = p.Unit,
                description = p.Description
            }),
            outputs = definition.Outputs.Select(o => new
            {
                name = o.Name,
                type = o.IsBoolean ? "boolean" : "float64",
                expression = o.Expression,
                unit = o.Unit,
                description = o.Description
            })
        };
        return JsonSerializer.Serialize(document, WriteOptions);
    }
}