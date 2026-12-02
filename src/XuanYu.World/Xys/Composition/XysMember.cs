using System.Collections.ObjectModel;
using System.Text.Json;

namespace XuanYu.World.Xys;

public sealed record XysMember(string Id, string Name, string TemplateId, int Count,
    IReadOnlyList<XysComponentUse> Components)
{
    internal static XysMember Read(JsonElement node, IReadOnlyDictionary<string, XysComponent> library,
        IReadOnlyDictionary<string, XysTemplate> templates)
    {
        XysJson.Shape(node, "id name description template count overrides", "id name template");
        string id = XysJson.Id(node.GetProperty("id"));
        string name = XysJson.Name(node.GetProperty("name"));
        string templateId = XysJson.Id(node.GetProperty("template"), "tpl.");
        int count = node.TryGetProperty("count", out var number) ? number.GetInt32() : 1;
        if (count < 1) throw new InvalidDataException("成员数量必须为正整数。");
        var uses = templates[templateId].Components.ToDictionary(v => v.Component.Schema.Id, StringComparer.Ordinal);
        if (node.TryGetProperty("overrides", out var overrides)) ApplyOverrides(overrides, library, uses);
        return new(id, name, templateId, count, Array.AsReadOnly(uses.Values.ToArray()));
    }

    private static void ApplyOverrides(JsonElement node, IReadOnlyDictionary<string, XysComponent> library,
        Dictionary<string, XysComponentUse> uses)
    {
        XysJson.Shape(node, "addComponents removeComponents values");
        var removed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in XysJson.OptionalArray(node, "removeComponents"))
        {
            string id = XysJson.Id(item, "cmp.");
            removed.Add(id);
            if (!uses.Remove(id)) throw new InvalidDataException($"成员没有可移除的组件：{id}");
        }
        foreach (var item in XysJson.OptionalArray(node, "addComponents"))
        {
            XysJson.Shape(item, "ref values", "ref");
            string id = XysJson.Id(item.GetProperty("ref"), "cmp.");
            if (removed.Contains(id)) throw new InvalidDataException($"成员不能同时增删同一组件：{id}");
            var use = library[id].Compile(item.TryGetProperty("values", out var values) ? values : null);
            if (!uses.TryAdd(id, use)) throw new InvalidDataException($"成员组件重复：{id}");
        }
        if (!node.TryGetProperty("values", out var overrides)) return;
        foreach (var entry in XysJson.Properties(overrides))
        {
            if (!uses.TryGetValue(entry.Name, out var use)) throw new InvalidDataException($"成员没有组件：{entry.Name}");
            var values = use.Values.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
            foreach (var p in use.Component.Compile(entry.Value).Values) values[p.Key] = p.Value;
            uses[entry.Name] = new(use.Component, new ReadOnlyDictionary<string, object?>(values));
        }
    }
}