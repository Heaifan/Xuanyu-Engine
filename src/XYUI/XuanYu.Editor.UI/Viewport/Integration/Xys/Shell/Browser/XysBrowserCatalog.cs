using XuanYu.Editor.Xya;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed class XysBrowserCatalog
{
    internal sealed record Entry(ProjectFileNode File, string Name, string Id, string Kind, bool Composite, Guid? Identity, XysAssetDocument? Document);
    internal ProjectFileNode Root { get; }
    internal IReadOnlyList<Entry> Entries { get; }

    internal XysBrowserCatalog(ProjectResources resources)
    {
        Root = ProjectCatalog.Read(resources.Project);
        Entries = Root.Descendants().Where(n => n.Kind == ProjectResourceKind.XysAsset)
            .Select(n => Read(resources, n)).ToArray();
    }

    private static Entry Read(ProjectResources resources, ProjectFileNode node)
    {
        try { return Describe(node, resources.ReadXysAsset(node.Path), resources.ReadIdentity(node.Path)); }
        catch (Exception e) { return new(node, node.Name, e.Message, "unreadable", false, null, null); }
    }

    private static Entry Describe(ProjectFileNode node, XysAssetDocument asset, Guid? identity) =>
        new(node, asset.Definition.GetProperty("name").GetString()!, asset.Id, asset.Kind,
            asset.Kind == "template" && asset.Definition.TryGetProperty("members", out var members) &&
            members.GetArrayLength() > 0, identity, asset);

    internal IEnumerable<Entry> ForLibrary(XysAssetDocument? current, string? path)
    {
        foreach (var entry in Entries)
            yield return current is not null && string.Equals(entry.File.Path, path, StringComparison.OrdinalIgnoreCase)
                ? Describe(entry.File, current, entry.Identity) : entry;
    }

    internal static bool Matches(Entry entry, string query, bool library) =>
        entry.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        (!library && entry.File.Path.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
        entry.Id.Contains(query, StringComparison.OrdinalIgnoreCase);
}