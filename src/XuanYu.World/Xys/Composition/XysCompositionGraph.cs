using System.Numerics;
using System.Text.Json;

namespace XuanYu.World.Xys;

internal static class XysCompositionGraph
{
    public static void Compile(JsonElement source, Dictionary<string, XysTemplate> templates,
        IReadOnlyDictionary<string, XysComponent> library)
    {
        foreach (var node in XysJson.Array(source.GetProperty("templates")))
        {
            string id = XysJson.Id(node.GetProperty("id"), "tpl.");
            var members = XysJson.OptionalArray(node, "members").Select(v => XysMember.Read(v, library, templates)).ToArray();
            if (members.Select(m => m.Id).Distinct(StringComparer.Ordinal).Count() != members.Length)
                throw new InvalidDataException($"成员 ID 重复：{id}");
            templates[id] = templates[id] with { Members = Array.AsReadOnly(members) };
        }
        var counts = new Dictionary<string, BigInteger>(StringComparer.Ordinal);
        var active = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in templates.Keys.ToArray()) Count(id, templates, counts, active);
        foreach (var pair in counts) templates[pair.Key] = templates[pair.Key] with { EntityCount = pair.Value };
    }

    private static BigInteger Count(string id, Dictionary<string, XysTemplate> templates,
        Dictionary<string, BigInteger> counts, HashSet<string> active)
    {
        if (counts.TryGetValue(id, out var cached)) return cached;
        if (!active.Add(id)) throw new InvalidDataException($"模板存在递归组成循环：{id}");
        BigInteger count = 1;
        foreach (var member in templates[id].Members)
            count += member.Count * Count(member.TemplateId, templates, counts, active);
        active.Remove(id); counts.Add(id, count); return count;
    }
}