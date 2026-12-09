using System.Text.Json;

namespace XuanYu.Core.Xyl;

public static class XylExperimentModelSnapshotJson
{
    public static JsonElement Capture(IXylExecutableModel model) => model switch
    {
        XylCompiledModel basic => Write("basic", XylModelJson.Serialize(basic)),
        XylCompiledMathModel math => Write("math", XylMathModelJson.Serialize(math.Definition), math.SnapshotReferences()),
        XylCompiledCompositeModel composite => Write("composite", XylCompositeJson.Serialize(composite),
            composite.SnapshotReferences()),
        _ => throw new XylModelException("不支持的实验模型类型。")
    };

    public static IXylExecutableModel Restore(JsonElement snapshot)
    {
        string source = snapshot.GetProperty("source").GetRawText();
        var references = snapshot.GetProperty("references").EnumerateObject()
            .ToDictionary(item => Guid.Parse(item.Name), item => Restore(item.Value));
        return snapshot.GetProperty("kind").GetString() switch
        {
            "basic" => XylModelJson.Deserialize(source),
            "math" => XylCompiledMathModel.Compile(XylMathModelJson.Deserialize(source), references.GetValueOrDefault),
            "composite" => XylCompositeJson.Deserialize(source, references.GetValueOrDefault),
            _ => throw new XylModelException("不支持的实验模型快照类型。")
        };
    }

    private static JsonElement Write(string kind, string source,
        IReadOnlyDictionary<Guid, IXylExecutableModel>? references = null) => JsonSerializer.SerializeToElement(new
    {
        kind,
        source = JsonSerializer.Deserialize<JsonElement>(source),
        references = references?.ToDictionary(item => item.Key, item => Capture(item.Value))
            ?? new Dictionary<Guid, JsonElement>()
    });
}