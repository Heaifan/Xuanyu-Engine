using System.Text.Json;
using System.Numerics;

namespace XuanYu.World.Xys;

public sealed record XysTemplate(string Id, string Name, IReadOnlyList<XysComponentUse> Components, bool HasComposition)
{
    public IReadOnlyList<XysMember> Members { get; internal init; } = [];
    public BigInteger EntityCount { get; internal init; } = BigInteger.One;
    public XysRepresentation? Representation { get; internal init; }
    internal bool HasDeferredLinks { get; init; }

    internal static XysTemplate Read(JsonElement node, IReadOnlyDictionary<string, XysComponent> library)
    {
        XysJson.Shape(node, "id name description components members relations bindings representation", "id name components");
        var uses = new List<XysComponentUse>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in XysJson.Array(node.GetProperty("components")))
        {
            XysJson.Shape(item, "ref values", "ref");
            string id = XysJson.Id(item.GetProperty("ref"), "cmp.");
            if (!ids.Add(id)) throw new InvalidDataException($"模板组件重复：{id}");
            uses.Add(library[id].Compile(item.TryGetProperty("values", out var values) ? values : null));
        }
        bool hasLinks = XysJson.OptionalArray(node, "relations").Any() | XysJson.OptionalArray(node, "bindings").Any();
        bool hasComposition = XysJson.OptionalArray(node, "members").Any() | hasLinks;
        return new(XysJson.Id(node.GetProperty("id"), "tpl."), XysJson.Name(node.GetProperty("name")),
            uses.AsReadOnly(), hasComposition)
        { Representation = XysRepresentation.Read(node), HasDeferredLinks = hasLinks };
    }
}