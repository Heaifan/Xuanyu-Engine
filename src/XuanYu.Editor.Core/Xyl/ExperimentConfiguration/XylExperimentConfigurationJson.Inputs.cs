using System.Text.Json;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylExperimentConfigurationJson
{
    private static object WriteInput(XylExperimentInput input) => input switch
    {
        XylExperimentInput.Default => new { kind = "default" },
        XylExperimentInput.Fixed fixedInput => new { kind = "fixed", value = WriteValue(fixedInput.Value) },
        XylExperimentInput.Bound bound => new { kind = "bound", objectId = bound.ObjectId, propertyId = bound.PropertyId },
        XylExperimentInput.Range range => new { kind = "range", start = range.Start, end = range.End, step = range.Step },
        XylExperimentInput.Sequence sequence => new { kind = "sequence", values = sequence.Values.Select(WriteValue) },
        XylExperimentInput.Uniform uniform => new { kind = "uniform", minimum = uniform.Minimum, maximum = uniform.Maximum },
        _ => throw new XylModelException("不支持的实验参数来源。")
    };

    private static XylExperimentInput ReadInput(JsonElement item) => item.GetProperty("kind").GetString() switch
    {
        "default" => new XylExperimentInput.Default(),
        "fixed" => new XylExperimentInput.Fixed(ReadValue(item.GetProperty("value"))),
        "bound" => new XylExperimentInput.Bound(item.GetProperty("objectId").GetGuid(), item.GetProperty("propertyId").GetGuid()),
        "range" => new XylExperimentInput.Range(item.GetProperty("start").GetDouble(),
            item.GetProperty("end").GetDouble(), item.GetProperty("step").GetDouble()),
        "sequence" => new XylExperimentInput.Sequence(Array.AsReadOnly(item.GetProperty("values")
            .EnumerateArray().Select(ReadValue).ToArray())),
        "uniform" => new XylExperimentInput.Uniform(item.GetProperty("minimum").GetDouble(), item.GetProperty("maximum").GetDouble()),
        _ => throw new XylModelException("不支持的实验参数来源。")
    };

    private static object WriteValue(XylValue value) => value.IsBoolean ? (object)value.AsBoolean() : value.AsNumber();

    private static XylValue ReadValue(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.True => XylValue.FromBoolean(true),
        JsonValueKind.False => XylValue.FromBoolean(false),
        JsonValueKind.Number => XylValue.FromNumber(value.GetDouble()),
        _ => throw new XylModelException("实验参数值必须为数字或布尔值。")
    };
}