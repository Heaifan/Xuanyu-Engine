using System.Text.Json.Nodes;

namespace XuanYu.World.Xys;

public sealed partial class XysAssetAssembler
{
    private readonly Func<Guid, XysAssetDocument?> _resolve;
    private readonly Dictionary<Guid, string> _ready = new();
    private readonly HashSet<Guid> _active = new();
    private readonly HashSet<string> _ids = new(StringComparer.Ordinal);
    private readonly Dictionary<string, JsonArray> _groups = new()
    {
        ["valueType"] = new(), ["property"] = new(),
        ["component"] = new(), ["template"] = new()
    };

    private XysAssetAssembler(Func<Guid, XysAssetDocument?> resolve) => _resolve = resolve;

    public static XysPackage Assemble(Guid root, Func<Guid, XysAssetDocument?> resolve)
    {
        var assembly = new XysAssetAssembler(resolve);
        assembly.Visit(root, "template");
        assembly.ConvertTypedValues();
        return XysPackage.Parse(new JsonObject
        {
            ["format"] = "XYS", ["version"] = XysPackage.Version,
            ["types"] = assembly._groups["valueType"],
            ["properties"] = assembly._groups["property"],
            ["components"] = assembly._groups["component"],
            ["templates"] = assembly._groups["template"]
        }.ToJsonString());
    }

    private string Visit(Guid guid, string kind)
    {
        if (_ready.TryGetValue(guid, out string? id))
        {
            if (!_groups[kind].Any(n => n!["id"]!.GetValue<string>() == id))
                throw new InvalidDataException($"资产类别不匹配：{guid}，需要 {kind}");
            return id;
        }
        if (!_active.Add(guid)) throw new InvalidDataException($"循环资产依赖：{guid}");
        var asset = _resolve(guid) ?? throw new InvalidDataException($"缺少资产：{guid}");
        if (asset.Kind != kind) throw new InvalidDataException($"资产类别不匹配：{guid}，需要 {kind}");
        if (!_ids.Add(asset.Id)) throw new InvalidDataException($"重复定义 ID：{asset.Id}");
        var node = JsonNode.Parse(asset.Definition.GetRawText())!.AsObject();
        ConvertDefinition(kind, node);
        _groups[kind].Add(node);
        _ready.Add(guid, asset.Id);
        _active.Remove(guid);
        return asset.Id;
    }

    private string Reference(JsonNode? node, string kind) =>
        _reverse ? ReverseReference(node, kind) : Guid.TryParse(node?.GetValue<string>(), out var guid) && guid != Guid.Empty
            ? Visit(guid, kind) : throw new InvalidDataException($"无效 {kind} GUID 引用：{node}");

    private void ConvertDefinition(string kind, JsonObject node)
    {
        switch (kind)
        {
            case "valueType":
                if (node["kind"]!.GetValue<string>() == "struct")
                    foreach (var field in node["fields"]!.AsArray()) ConvertField(field!.AsObject());
                break;
            case "property": ConvertField(node); break;
            case "component": ConvertComponent(node); break;
            case "template": ConvertTemplate(node); break;
        }
    }
    private void ConvertTypedValues()
    {
        var processed = new HashSet<JsonNode>();
        while (true)
        {
            var pending = _groups.SelectMany(g => g.Value.Select(n => (Kind: g.Key, Node: n!.AsObject())))
                .Where(x => !processed.Contains(x.Node)).ToArray();
            if (pending.Length == 0) return;
            foreach (var item in pending)
            {
                processed.Add(item.Node);
                ConvertAssetValues(item.Kind, item.Node);
            }
        }
    }

    private JsonObject Definition(string kind, string id) => _groups[kind].Select(n => n!.AsObject())
        .Single(n => n["id"]!.GetValue<string>() == id);

}