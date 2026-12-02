using System.Text.Json.Nodes;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xys;

public enum XysImportMode { Create, Merge, Replace }

public sealed class XysImportPreview
{
    internal XysPackage Original { get; }
    internal XysPackage Candidate { get; }
    public IReadOnlyList<string> Changes { get; }
    public string ResultSource => Candidate.ToJson();
    internal XysImportPreview(XysPackage original, XysPackage candidate, string[] changes)
    { Original = original; Candidate = candidate; Changes = Array.AsReadOnly(changes); }

    internal static XysImportPreview Build(XysPackage original, string source, XysImportMode mode)
    {
        var incoming = JsonNode.Parse(source)!.AsObject();
        if (incoming["format"]?.GetValue<string>() != "XYS" || incoming["version"]?.GetValue<string>() != "0.1.0")
            throw new InvalidDataException("导入需要 XYS v0.1.0 资源包。");
        var result = JsonNode.Parse(original.ToJson())!.AsObject();
        foreach (var entry in incoming)
        {
            if (entry.Key is "format" or "version") continue;
            if (!XysResourceEdits.Sections.Contains(entry.Key)) throw new InvalidDataException($"未知资源区：{entry.Key}");
            MergeArray(result[entry.Key]!.AsArray(), entry.Value!.AsArray(), mode, true);
        }
        var candidate = XysPackage.Parse(result.ToJsonString());
        return new(original, candidate, XysImportDiff.Compare(original, candidate));
    }

    private static void MergeArray(JsonArray target, JsonArray source, XysImportMode mode, bool resources)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in source.OfType<JsonObject>())
        {
            string id = XysResourceEdits.Id(item);
            if (!seen.Add(id)) throw new InvalidDataException($"导入 ID 重复：{id}");
            var existing = target.OfType<JsonObject>().SingleOrDefault(n => XysResourceEdits.Id(n) == id);
            if (existing is null) { target.Add(item.DeepClone()); continue; }
            if (mode == XysImportMode.Create) throw new InvalidDataException($"资源 ID 已存在：{id}");
            if (mode == XysImportMode.Replace) { XysResourceEdits.Replace(target, id, item); continue; }
            foreach (var entry in item)
            {
                if (resources && (entry.Key is "fields" or "members") &&
                    (id.StartsWith("cmp.", StringComparison.Ordinal) || id.StartsWith("type.", StringComparison.Ordinal)) &&
                    existing[entry.Key] is JsonArray old && entry.Value is JsonArray next)
                    MergeArray(old, next, mode, false);
                else if (entry.Key != "id") existing[entry.Key] = entry.Value?.DeepClone();
            }
        }
        if (source.Any(n => n is not JsonObject)) throw new InvalidDataException("资源数组必须包含 JSON 对象。");
    }
}