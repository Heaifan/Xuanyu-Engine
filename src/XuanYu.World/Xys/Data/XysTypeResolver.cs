using System.Collections.Immutable;
using System.Text.Json;

namespace XuanYu.World.Xys;

internal sealed partial class XysTypeResolver
{
    private readonly Dictionary<string, JsonElement> _definitions;
    private readonly Dictionary<string, XysType> _resolved = new(StringComparer.Ordinal);
    private readonly HashSet<string> _visiting = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, XysType> Types => _resolved;

    public XysTypeResolver(JsonElement types)
    {
        _definitions = XysJson.Array(types).ToDictionary(v => XysJson.Id(v.GetProperty("id"), "type."),
            StringComparer.Ordinal);
        foreach (string id in _definitions.Keys) ResolveName(id);
    }

    public XysType Resolve(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.String) return ResolveName(XysJson.Text(node));
        var p = XysJson.Properties(node).Single();
        XysType item = Resolve(p.Value);
        return p.Name switch
        {
            "list" => new XysType<ImmutableArray<object?>>(v => XysJson.Array(v).Select(item.Read).ToImmutableArray()),
            "map" => new XysType<ImmutableDictionary<string, object?>>(v => XysJson.Properties(v)
                .ToImmutableDictionary(p => p.Name, p => item.Read(p.Value), StringComparer.Ordinal)),
            "optional" => new XysType<XysOptional>(v => v.ValueKind == JsonValueKind.Null
                ? new(false, null) : new(true, item.Read(v))),
            _ => throw new InvalidDataException($"未知集合类型：{p.Name}")
        };
    }

    private XysType ResolveName(string id)
    {
        if (XysPrimitiveTypes.Find(id) is { } primitive) return primitive;
        if (_resolved.TryGetValue(id, out var ready)) return ready;
        if (!_definitions.TryGetValue(id, out var node)) throw new InvalidDataException($"未知数据类型：{id}");
        if (!_visiting.Add(id)) throw new InvalidDataException($"循环值类型：{id}");
        _ = XysJson.Name(node.GetProperty("name"));
        XysType type = XysJson.Text(node.GetProperty("kind")) switch
        {
            "enum" => EnumType(node),
            "struct" => StructType(node),
            _ => throw new InvalidDataException($"未知自定义类型：{id}")
        };
        _resolved.Add(id, type);
        _visiting.Remove(id);
        return type;
    }
}

public readonly record struct XysOptional(bool HasValue, object? Value);