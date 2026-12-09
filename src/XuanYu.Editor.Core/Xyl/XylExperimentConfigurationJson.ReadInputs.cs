using System.Text.Json;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylExperimentConfigurationJson
{
    private static IReadOnlyDictionary<XylExperimentPair, IReadOnlyDictionary<string, XylExperimentInput>> ReadInputs(
        JsonElement root, XylExperimentObjectMaterial[] objects, XylExperimentModelEntry[] models)
    {
        var objectMap = objects.ToDictionary(item => item.Object.Id, item => item.Object);
        var modelMap = models.ToDictionary(item => item.InstanceId);
        var result = new Dictionary<XylExperimentPair, IReadOnlyDictionary<string, XylExperimentInput>>();
        foreach (var item in root.GetProperty("inputs").EnumerateArray())
        {
            var objectValue = item.GetProperty("objectId");
            Guid? objectId = objectValue.ValueKind == JsonValueKind.Null ? null : objectValue.GetGuid();
            Guid modelId = item.GetProperty("modelId").GetGuid();
            if (objectId is Guid id && !objectMap.ContainsKey(id))
                throw new XylModelException("实验参数关联了不存在的对象实例。");
            if (!modelMap.TryGetValue(modelId, out var model))
                throw new XylModelException("实验参数关联了不存在的模型实例。");
            var values = ReadParameters(item, model, objectMap);
            if (!result.TryAdd(new(objectId, modelId), values))
                throw new XylModelException("实验对象与模型的参数组合重复。");
        }
        return result;
    }

    private static IReadOnlyDictionary<string, XylExperimentInput> ReadParameters(JsonElement item,
        XylExperimentModelEntry model, IReadOnlyDictionary<Guid, XylExperimentObject> objects)
    {
        var names = model.Model.Parameters.Select(parameter => parameter.Name).ToHashSet(StringComparer.Ordinal);
        var values = new Dictionary<string, XylExperimentInput>(StringComparer.Ordinal);
        foreach (var property in item.GetProperty("parameters").EnumerateObject())
        {
            if (!names.Contains(property.Name)) throw new XylModelException("未知实验参数：" + property.Name);
            var input = ReadInput(property.Value);
            if (input is XylExperimentInput.Bound bound && (!objects.TryGetValue(bound.ObjectId, out var target) ||
                !target.Properties.Any(value => value.Id == bound.PropertyId)))
                throw new XylModelException("实验参数绑定目标不存在：" + property.Name);
            if (!values.TryAdd(property.Name, input)) throw new XylModelException("实验参数重复：" + property.Name);
        }
        return values;
    }
}