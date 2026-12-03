using System.Text.Json.Nodes;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xys;

internal static class XysImportDiff
{
    public static string[] Compare(XysPackage original, XysPackage candidate)
    {
        var before = JsonNode.Parse(original.ToJson())!.AsObject();
        var after = JsonNode.Parse(candidate.ToJson())!.AsObject();
        var changes = new List<string>();
        foreach (var entry in before)
            if (entry.Value is JsonArray array)
                CompareArray(array, after[entry.Key]!.AsArray(), entry.Key, changes);
        return changes.ToArray();
    }
    private static void CompareArray(JsonArray before, JsonArray after, string path, List<string> changes)
    {
        var old = before.OfType<JsonObject>().ToDictionary(XysResourceEdits.Id);
        var next = after.OfType<JsonObject>().ToDictionary(XysResourceEdits.Id);
        foreach (string id in old.Keys.Union(next.Keys))
        {
            string key = path + "/" + id;
            if (!old.TryGetValue(id, out var left)) { changes.Add("新增 | " + key); continue; }
            if (!next.TryGetValue(id, out var right)) { changes.Add("删除 | " + key); continue; }
            if (JsonNode.DeepEquals(left, right)) continue;
            changes.Add("修改 | " + key);
            foreach (string property in left.Select(p => p.Key).Union(right.Select(p => p.Key)))
            {
                if (JsonNode.DeepEquals(left[property], right[property])) continue;
                if (property is "fields" or "members" && left[property] is JsonArray a && right[property] is JsonArray b)
                    CompareArray(a, b, key + "/" + property, changes);
                else changes.Add($"  {property}: {left[property]?.ToJsonString() ?? "∅"} → {right[property]?.ToJsonString() ?? "∅"}");
            }
        }
    }
}