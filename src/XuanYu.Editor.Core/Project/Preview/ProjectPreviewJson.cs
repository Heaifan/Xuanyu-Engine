using System.Text.Json;
using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace XuanYu.Editor.Xya;

public sealed class ProjectPreviewJson
{
    private static readonly JsonSerializerOptions Options = new()
    { WriteIndented = true, Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    public JsonElement Root { get; }
    private ProjectPreviewJson(JsonElement root) => Root = root;
    public static ProjectPreviewJson Read(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > ProjectPreviewData.JsonLimit)
            throw new InvalidDataException("JSON 超出 4 MiB 结构预览上限。");
        using var reader = new StreamReader(stream);
        using var document = JsonDocument.Parse(reader.ReadToEnd());
        return new(document.RootElement.Clone());
    }

    public bool IsXys => Root.ValueKind == JsonValueKind.Object && Root.TryGetProperty("format", out var format) &&
        format.ValueKind == JsonValueKind.String && format.GetString() == "XYS";
    public string RootType => Root.ValueKind.ToString();
    public int? TopCount => Root.ValueKind switch
    {
        JsonValueKind.Object => Root.EnumerateObject().Count(),
        JsonValueKind.Array => Root.GetArrayLength(),
        _ => null
    };
    public string Field(string name) => Root.ValueKind == JsonValueKind.Object && Root.TryGetProperty(name, out var value)
        ? value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? "—",
            JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.GetRawText(),
            _ => "—"
        } : "—";
    public int? ArrayCount(string name) => Root.ValueKind == JsonValueKind.Object &&
        Root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array ? value.GetArrayLength() : null;
    public ProjectPreviewText Formatted() => ProjectPreviewData.Limit(JsonSerializer.Serialize(Root, Options));
}