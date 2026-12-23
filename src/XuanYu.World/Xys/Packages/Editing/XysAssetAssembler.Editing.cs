using System.Text.Json.Nodes;

namespace XuanYu.World.Xys;

public sealed partial class XysAssetAssembler
{
    private bool _reverse;
    private Action<Guid>? _referenceObserver;

    public static XysPackage AssembleForEditing(IReadOnlyDictionary<Guid, XysAssetDocument> assets)
    {
        var assembly = new XysAssetAssembler(id => assets.GetValueOrDefault(id));
        foreach (var pair in assets) assembly.Visit(pair.Key, pair.Value.Kind);
        assembly.ConvertTypedValues();
        return XysPackage.Parse(new JsonObject
        {
            ["format"] = "XYS", ["version"] = XysPackage.Version,
            ["types"] = assembly._groups["valueType"], ["properties"] = assembly._groups["property"],
            ["components"] = assembly._groups["component"], ["templates"] = assembly._groups["template"]
        }.ToJsonString());
    }

    public static JsonObject ExportDefinition(XysPackage package, XysAssetDocument asset,
        IReadOnlyDictionary<Guid, XysAssetDocument> assets) => ExportDefinition(package, asset, assets, null);

    public static IReadOnlyCollection<Guid> InspectDefinitionReferences(XysPackage package, XysAssetDocument asset,
        IReadOnlyDictionary<Guid, XysAssetDocument> assets)
    {
        var references = new HashSet<Guid>();
        _ = ExportDefinition(package, asset, assets, id => references.Add(id));
        return references;
    }

    private static JsonObject ExportDefinition(XysPackage package, XysAssetDocument asset,
        IReadOnlyDictionary<Guid, XysAssetDocument> assets, Action<Guid>? observer)
    {
        var assembly = new XysAssetAssembler(id => assets.GetValueOrDefault(id)) { _reverse = true, _referenceObserver = observer };
        foreach (var pair in assets) assembly._ready.Add(pair.Key, pair.Value.Id);
        var root = JsonNode.Parse(package.ToJson())!.AsObject();
        foreach (string kind in assembly._groups.Keys.ToArray())
            assembly._groups[kind] = root[EditingSection(kind)]!.DeepClone().AsArray();
        var definition = assembly.Definition(asset.Kind, asset.Id).DeepClone().AsObject();
        // Typed values still need projected field IDs and types before references become GUIDs.
        assembly.ConvertAssetValues(asset.Kind, definition);
        assembly.ConvertDefinition(asset.Kind, definition);
        return definition;
    }

    public static string EditingSection(string kind) => kind switch
    {
        "valueType" => "types", "property" => "properties", "component" => "components",
        "template" => "templates", _ => throw new ArgumentException("未知资产类别。", nameof(kind))
    };

    private string ReverseReference(JsonNode? node, string kind)
    {
        string id = node!.GetValue<string>();
        _ = Definition(kind, id);
        Guid guid = _ready.Single(pair => pair.Value == id).Key;
        _referenceObserver?.Invoke(guid);
        return guid.ToString("D");
    }
}