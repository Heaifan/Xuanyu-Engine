using System.Text.Json;

namespace XuanYu.World.Xys;

public sealed class XysAssetDocument
{
    public const string Version = "0.3.0";
    public const string Extension = ".xys";
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All) };

    private XysAssetDocument(string kind, JsonElement definition)
    {
        Kind = kind;
        Definition = definition.Clone();
    }

    public string Kind { get; }
    public JsonElement Definition { get; }
    public string Id => Definition.GetProperty("id").GetString()!;

    public static XysAssetDocument Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            XysJson.Shape(root, "format version kind definition", "format version kind definition");
            if (XysJson.Text(root.GetProperty("format")) != "XYS" ||
                XysJson.Text(root.GetProperty("version")) != Version)
                throw new InvalidDataException("无效的 XYS 独立资产协议。");
            string kind = XysJson.Text(root.GetProperty("kind"));
            var definition = root.GetProperty("definition");
            ValidateDefinition(kind, definition);
            return new(kind, definition);
        }
        catch (Exception error) when (error is JsonException or ArgumentException or
            InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw new InvalidDataException($"XYS 独立资产无效：{error.Message}", error);
        }
    }

    private static void ValidateDefinition(string kind, JsonElement definition)
    {
        string prefix = kind switch
        {
            "valueType" => "type.",
            "property" => "property.",
            "component" => "cmp.",
            "template" => "tpl.",
            _ => throw new InvalidDataException($"未知 XYS 资产类别：{kind}")
        };
        _ = XysJson.Id(definition.GetProperty("id"), prefix);
        _ = XysJson.Name(definition.GetProperty("name"));
    }

    public string ToJson() => JsonSerializer.Serialize(new
    {
        format = "XYS", version = Version, kind = Kind, definition = Definition
    }, Options);

    public static XysAssetDocument Load(string path) => Parse(File.ReadAllText(path));
    public void Save(string path) => File.WriteAllText(path, ToJson());
}