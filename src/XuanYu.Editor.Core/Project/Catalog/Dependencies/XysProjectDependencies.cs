using System.Text.Json;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

public static class XysProjectDependencies
{
    public sealed record Asset(string Path, Guid? Identity, XysAssetDocument? Document);

    public static ProjectDependencyTree Create(IEnumerable<Asset> assets)
    {
        var items = assets.ToArray();
        var identities = items.Where(a => a.Identity.HasValue)
            .GroupBy(a => a.Identity!.Value).Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single());
        var links = items.ToDictionary(a => a.Path, a => References(a.Document)
            .Where(r => identities.TryGetValue(r.Id, out var target) && target.Document?.Kind == r.Kind)
            .Select(r => identities[r.Id].Path).ToArray(), StringComparer.Ordinal);
        return new(links);
    }

    private static IEnumerable<(Guid Id, string Kind)> References(XysAssetDocument? document)
    {
        if (document is null) yield break;
        var definition = document.Definition;
        if (document.Kind == "component")
            foreach (var id in ReadRefs(definition, "properties", "ref")) yield return (id, "property");
        if (document.Kind != "template") yield break;
        foreach (var id in ReadRefs(definition, "components", "ref")) yield return (id, "component");
        foreach (var member in Items(definition, "members"))
        {
            if (ReadId(member, "template") is { } template) yield return (template, "template");
            if (member.TryGetProperty("overrides", out var overrides))
                foreach (var id in ReadRefs(overrides, "addComponents", "ref")) yield return (id, "component");
        }
    }

    private static IEnumerable<Guid> ReadRefs(JsonElement owner, string array, string field) =>
        Items(owner, array).Select(item => ReadId(item, field)).OfType<Guid>();

    private static IEnumerable<JsonElement> Items(JsonElement owner, string array) =>
        owner.ValueKind == JsonValueKind.Object && owner.TryGetProperty(array, out var value) &&
        value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.Object) : [];

    private static Guid? ReadId(JsonElement owner, string field) =>
        owner.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String &&
        Guid.TryParse(value.GetString(), out var id) && id != Guid.Empty ? id : null;
}