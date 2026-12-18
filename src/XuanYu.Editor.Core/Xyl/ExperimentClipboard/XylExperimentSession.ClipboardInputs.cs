using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylExperimentSession
{
    private Dictionary<XylExperimentPair, IReadOnlyDictionary<string, XylExperimentInput>> CopyInputSettings(
        XylExperimentSessionState snapshot, List<XylExperimentObjectMaterial> objects, List<XylExperimentModelEntry> models,
        Dictionary<Guid, PastedObject> objectMap, Dictionary<Guid, Guid> modelMap)
    {
        var inputs = new Dictionary<XylExperimentPair, IReadOnlyDictionary<string, XylExperimentInput>>(State.Inputs);
        var byObject = objects.ToDictionary(o => o.Object.Id, o => o.Object);
        var byModel = models.ToDictionary(m => m.InstanceId, m => m.Model);
        var originals = snapshot.Models.ToDictionary(m => m.InstanceId, m => m.Model);
        foreach (var (pair, configured) in snapshot.Inputs)
        {
            var objectIds = new List<Guid?>(); var modelIds = new List<Guid>();
            if (pair.ObjectId is Guid id)
            {
                if (byObject.ContainsKey(id)) objectIds.Add(id);
                if (objectMap.TryGetValue(id, out var copy)) objectIds.Add(copy.Id);
            }
            else if (objects.Count == 0) objectIds.Add(null);
            if (byModel.ContainsKey(pair.ModelId)) modelIds.Add(pair.ModelId);
            if (modelMap.TryGetValue(pair.ModelId, out var copiedModel)) modelIds.Add(copiedModel);
            foreach (var objectId in objectIds)
                foreach (var modelId in modelIds)
                {
                    var target = new XylExperimentPair(objectId, modelId);
                    if (target == pair) continue;
                    var values = CopyPairInputs(configured, originals[pair.ModelId], byModel[modelId],
                        byObject, objectMap, objectId != pair.ObjectId);
                    if (values.Count > 0) inputs.Add(target, values);
                }
        }
        return inputs;
    }

    private static Dictionary<string, XylExperimentInput> CopyPairInputs(
        IReadOnlyDictionary<string, XylExperimentInput> configured, IXylExecutableModel original, IXylExecutableModel target,
        Dictionary<Guid, XylExperimentObject> objects, Dictionary<Guid, PastedObject> copies, bool copiedObject)
    {
        var values = new Dictionary<string, XylExperimentInput>(StringComparer.Ordinal);
        foreach (var (name, input) in configured)
        {
            var parameter = target.Parameters.FirstOrDefault(p => p.Name == name);
            if (parameter is null || !original.Parameters.Any(p => p.Name == name && p.Unit == parameter.Unit &&
                p.DefaultValue.IsBoolean == parameter.DefaultValue.IsBoolean)) continue;
            if (input is not XylExperimentInput.Bound bound) { values.Add(name, input); continue; }
            if ((copiedObject || !objects.ContainsKey(bound.ObjectId)) && copies.TryGetValue(bound.ObjectId, out var copy))
            {
                if (!copy.Properties.TryGetValue(bound.PropertyId, out Guid propertyId)) continue;
                bound = new(copy.Id, propertyId);
            }
            // 粘贴时外部引用可能已删除或改型，仅保留仍可解析的输入绑定。
            if (objects.TryGetValue(bound.ObjectId, out var source) && source.Properties.Any(p =>
                p.Id == bound.PropertyId && p.Value.IsBoolean == parameter.DefaultValue.IsBoolean)) values.Add(name, bound);
        }
        return values;
    }
}