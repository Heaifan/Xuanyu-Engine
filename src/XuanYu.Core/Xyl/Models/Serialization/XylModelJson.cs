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
        return XylCompiledModel.Compile(ReadDefinition(document.RootElement, "$"));
    }

    internal static XylModelDefinition ReadDefinition(JsonElement root, string path)
    {
        CheckObject(root, path, "version", "name", "description", "parameters", "outputs");
        string version = ReadString(root, "version", path);
        if (version != Version)
            throw Invalid(path + ".version", $"不支持的 XYL 模型版本：{version}");
        return new XylModelDefinition(ReadString(root, "name", path),
            ReadArray(root, "parameters", ReadParameter, path), ReadArray(root, "outputs", ReadOutput, path),
            ReadString(root, "description", path, optional: true));
    }

    public static string Serialize(XylCompiledModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return JsonSerializer.Serialize(WriteDefinition(model.Definition), WriteOptions);
    }

    internal static object WriteDefinition(XylModelDefinition definition) => new
    {
        version = Version,
        name = definition.Name,
        description = definition.Description,
        parameters = definition.Parameters.Select(WriteParameter),
        outputs = definition.Outputs.Select(o => new
        {
            name = o.Name,
            type = o.IsBoolean ? "boolean" : "float64",
            expression = o.Expression,
            unit = o.Unit,
            description = o.Description
        })
    };
}