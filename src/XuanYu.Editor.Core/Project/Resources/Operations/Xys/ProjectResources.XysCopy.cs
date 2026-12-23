using System.Text;
using System.Text.Json.Nodes;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private static void CopyEntryFile(string source, string target, bool register, bool newDefinition)
    {
        if (!newDefinition || !Path.GetExtension(source).Equals(XysAssetDocument.Extension, StringComparison.OrdinalIgnoreCase))
        { CopyFile(source, target, register); return; }
        var asset = XysAssetDocument.Load(source);
        var root = JsonNode.Parse(asset.ToJson())!.AsObject();
        root["definition"]!["id"] = asset.Id[..(asset.Id.IndexOf('.') + 1)] + "a" + Guid.NewGuid().ToString("N");
        var copy = XysAssetDocument.Parse(root.ToJsonString());
        WriteFile(target, output => output.Write(Encoding.UTF8.GetBytes(copy.ToJson())), register);
    }
}