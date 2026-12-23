using System.Text.Json.Nodes;

namespace XuanYu.Editor.Xys;

public sealed class XysAssetDefinitionAdapter(XysAssetEditDocument document)
{
    public JsonObject ReadDefinition() =>
        JsonNode.Parse(document.Source)!["definition"]!.AsObject();

    public bool ApplyDefinition(JsonObject definition) => document.Edit(current =>
    {
        current.Clear();
        foreach (var entry in definition)
            current.Add(entry.Key, entry.Value?.DeepClone());
    });
}