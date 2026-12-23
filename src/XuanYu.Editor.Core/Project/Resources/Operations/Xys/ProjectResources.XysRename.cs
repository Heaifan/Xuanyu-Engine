using System.Text.Json.Nodes;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private static string? XysRenamedSource(string source, string target)
    {
        var asset = XysAssetDocument.Load(source);
        string name = Path.GetFileNameWithoutExtension(target);
        if (asset.Definition.GetProperty("name").GetString() == name) return null;
        var root = JsonNode.Parse(asset.ToJson())!.AsObject();
        root["definition"]!["name"] = name;
        return XysAssetDocument.Parse(root.ToJsonString()).ToJson();
    }
}