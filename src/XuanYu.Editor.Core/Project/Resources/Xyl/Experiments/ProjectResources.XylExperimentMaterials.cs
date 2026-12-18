using System.Text.Json.Nodes;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    private XylExperimentSessionState WriteExperimentMaterials(XylExperimentSessionState state, string objects, string models, bool rebind)
    {
        Guid WriteMaterial(string folder, string name, string source)
        {
            string path = Destination(folder == "Objects" ? objects : models, name);
            WriteExperimentText(path, source);
            return ReadRegistered(path)!.Value;
        }
        var materialState = WriteExperimentMaterialSources(state, WriteMaterial);
        if (!rebind) return state;
        var loader = new XylAssetLoader(this);
        return materialState with { Models = materialState.Models.Select(m =>
            m with { Model = loader.Load(m.AssetId)! }).ToArray() };
    }

    private static XylExperimentSessionState WriteExperimentMaterialSources(XylExperimentSessionState state,
        Func<string, string, string, Guid> write)
    {
        var objects = new List<XylExperimentObjectMaterial>();
        var models = new List<XylExperimentModelEntry>();
        int index = 0;
        foreach (var item in state.Objects)
        {
            Guid id = write("Objects", MaterialFileName(++index, item.Object.Name, XylObjectExtension),
                XylExperimentJson.SerializeObject(item.Object));
            objects.Add(item with { AssetId = id });
        }
        index = 0;
        foreach (var item in state.Models)
        {
            var snapshot = JsonNode.Parse(XylExperimentModelSnapshotJson.Capture(item.Model).GetRawText())!.AsObject();
            Guid id = WriteExperimentModel(snapshot, item.Name, ref index, write);
            models.Add(item with { AssetId = id });
        }
        return state with { Objects = objects.ToArray(), Models = models.ToArray() };
    }

    private static Guid WriteExperimentModel(JsonObject snapshot, string name, ref int index,
        Func<string, string, string, Guid> write)
    {
        var source = snapshot["source"]!.AsObject();
        var kind = snapshot["kind"]!.GetValue<string>();
        var ids = new Dictionary<Guid, Guid>();
        foreach (var entry in snapshot["references"]!.AsObject())
        {
            var child = entry.Value!.AsObject();
            string childName = child["source"]!["name"]!.GetValue<string>();
            ids.Add(Guid.Parse(entry.Key), WriteExperimentModel(child, childName, ref index, write));
        }
        // 独立材料的引用映射不修改实验内部已编译的快照。
        if (kind == "math" && source["references"] is JsonObject refs)
            foreach (var key in refs.Select(p => p.Key).ToArray())
                refs[key] = ids[Guid.Parse(refs[key]!.GetValue<string>())].ToString("D");
        if (kind == "composite")
            foreach (var step in source["steps"]!.AsArray())
                if (step!["modelId"] is JsonNode id)
                    step["modelId"] = ids[Guid.Parse(id.GetValue<string>())].ToString("D");
        string extension = kind == "composite" ? XylCompositeModelExtension : XylModelExtension;
        return write("Models", MaterialFileName(++index, name, extension), source.ToJsonString());
    }

    private static string MaterialFileName(int index, string name, string extension)
    {
        string safe = string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ||
            "/\\:*?\"<>|".Contains(c) ? '_' : c)).Trim().TrimEnd('.');
        return $"{index:00}_{safe}{extension}";
    }
}