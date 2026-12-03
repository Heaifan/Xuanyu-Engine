using System.Collections.ObjectModel;
using System.Text.Json;
using XuanYu.World.Ecs;

namespace XuanYu.World.Xys;

public sealed class XysComponent
{
    public string Name { get; }
    public DynamicComponentSchema Schema { get; }
    public IReadOnlyDictionary<string, XysField> Fields { get; }

    private XysComponent(string id, string name, XysField[] fields)
    {
        Name = name;
        Fields = new ReadOnlyDictionary<string, XysField>(fields.ToDictionary(f => f.Id, StringComparer.Ordinal));
        Schema = new(id, fields.Select(f => f.Type.CreateField(f.Id, f.DefaultValue)));
    }

    internal static XysComponent Read(JsonElement node, IReadOnlyDictionary<string, XysField> properties)
    {
        XysJson.Shape(node, "id name properties description", "id name properties");
        return new(XysJson.Id(node.GetProperty("id"), "cmp."), XysJson.Name(node.GetProperty("name")),
            XysJson.Array(node.GetProperty("properties")).Select(v => ResolveProperty(v, properties)).ToArray());
    }

    private static XysField ResolveProperty(JsonElement node, IReadOnlyDictionary<string, XysField> properties)
    {
        XysJson.Shape(node, "ref default", "ref");
        var definition = properties[XysJson.Id(node.GetProperty("ref"), "property.")];
        return node.TryGetProperty("default", out var value)
            ? definition with { DefaultValue = definition.Type.Read(value) }
            : definition;
    }

    internal XysComponentUse Compile(JsonElement? values)
    {
        var typed = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (values is { } node)
            foreach (var p in XysJson.Properties(node)) typed.Add(p.Name, Fields[p.Name].Type.Read(p.Value));
        return new(this, new ReadOnlyDictionary<string, object?>(typed));
    }
}