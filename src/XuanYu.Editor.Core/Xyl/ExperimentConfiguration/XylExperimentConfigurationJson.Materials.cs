using System.Text.Json;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylExperimentConfigurationJson
{
    private static XylExperimentObjectMaterial[] ReadObjects(JsonElement root)
    {
        var materials = new List<XylExperimentObjectMaterial>();
        foreach (var item in root.GetProperty("objects").EnumerateArray())
        {
            var value = XylExperimentJson.DeserializeObject(item.GetProperty("source").GetRawText()) with { XysTemplateId = null };
            if (materials.Any(material => material.Object.Id == value.Id))
                throw new XylModelException("实验对象实例 GUID 重复。");
            materials.Add(new(item.GetProperty("assetId").GetGuid(), value));
        }
        return materials.ToArray();
    }

    private static XylExperimentModelEntry[] ReadModels(JsonElement root)
    {
        var ids = new HashSet<Guid>();
        var models = new List<XylExperimentModelEntry>();
        foreach (var item in root.GetProperty("models").EnumerateArray())
        {
            Guid instanceId = item.GetProperty("instanceId").GetGuid();
            if (instanceId == Guid.Empty || !ids.Add(instanceId))
                throw new XylModelException("实验模型实例 GUID 无效或重复。");
            string name = item.GetProperty("name").GetString() ?? "";
            if (string.IsNullOrWhiteSpace(name)) throw new XylModelException("实验模型名称不能为空。");
            models.Add(new(item.GetProperty("assetId").GetGuid(), name,
                XylExperimentModelSnapshotJson.Restore(item.GetProperty("snapshot"))) { InstanceId = instanceId });
        }
        return models.ToArray();
    }
}