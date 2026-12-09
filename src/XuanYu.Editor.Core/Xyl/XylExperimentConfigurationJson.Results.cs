using System.Text.Json;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylExperimentConfigurationJson
{
    internal static JsonElement WriteResult(XylExperimentResult result) => JsonSerializer.SerializeToElement(new
    {
        seed = result.Seed, plannedRuns = result.PlannedRuns, cancelled = result.Cancelled,
        samples = result.Samples.Select(s => new
        {
            caseIndex = s.CaseIndex, objectId = s.ObjectId, modelId = s.ModelId,
            combinationIndex = s.CombinationIndex, repeatIndex = s.RepeatIndex,
            inputs = s.Inputs.ToDictionary(p => p.Key, p => WriteValue(p.Value)),
            outputs = s.Outputs?.ToDictionary(p => p.Key, p => WriteValue(p.Value)), error = s.Error
        })
    });

    internal static XylExperimentResult ReadResult(JsonElement root, XylExperimentSessionState state)
    {
        var session = new XylExperimentSession(); session.RestoreConfiguration(state);
        var plan = session.Plan();
        int seed = root.GetProperty("seed").GetInt32(), count = root.GetProperty("plannedRuns").GetInt32();
        bool cancelled = root.GetProperty("cancelled").GetBoolean();
        var rows = root.GetProperty("samples");
        int length = rows.GetArrayLength();
        if (seed != plan.Seed || count != plan.PlannedRuns || length > count || (!cancelled && length != count))
            throw new JsonException("实验结果与运行配置不一致。");
        var samples = new List<XylExperimentSample>(length);
        int caseIndex = 0, run = 0;
        foreach (var row in rows.EnumerateArray())
        {
            var expected = plan.Preview[caseIndex];
            var sample = ReadSample(row);
            if (sample.CaseIndex != expected.CaseIndex || sample.ObjectId != expected.ObjectId ||
                sample.ModelId != expected.ModelId || sample.CombinationIndex != run / expected.Repetitions ||
                sample.RepeatIndex != run % expected.Repetitions)
                throw new JsonException("实验样本顺序或实例身份与运行配置不一致。");
            var model = state.Models[caseIndex % state.Models.Length].Model;
            if (sample.Inputs.Count != model.Parameters.Count || model.Parameters.Any(p =>
                !sample.Inputs.TryGetValue(p.Name, out var v) || v.IsBoolean != p.DefaultValue.IsBoolean))
                throw new JsonException("实验样本输入与模型不一致。");
            if (sample.Succeeded != (sample.Outputs is not null) || sample.Outputs is { } outputs &&
                (outputs.Count != model.OutputPorts.Count || model.OutputPorts.Any(p =>
                    !outputs.TryGetValue(p.Name, out var v) || v.IsBoolean != p.IsBoolean)))
                throw new JsonException("实验样本输出或失败状态不一致。");
            samples.Add(sample);
            if (++run == expected.PlannedRuns) { caseIndex++; run = 0; }
        }
        return new(seed, count, cancelled, samples.AsReadOnly());
    }

    private static XylExperimentSample ReadSample(JsonElement row)
    {
        var obj = row.GetProperty("objectId"); var outputs = row.GetProperty("outputs");
        return new(row.GetProperty("caseIndex").GetInt32(), obj.ValueKind == JsonValueKind.Null ? null : obj.GetGuid(),
            row.GetProperty("modelId").GetGuid(), row.GetProperty("combinationIndex").GetInt32(),
            row.GetProperty("repeatIndex").GetInt32(), ReadValues(row.GetProperty("inputs")),
            outputs.ValueKind == JsonValueKind.Null ? null : ReadValues(outputs), row.GetProperty("error").GetString());
    }

    private static IReadOnlyDictionary<string, XylValue> ReadValues(JsonElement values) =>
        values.EnumerateObject().ToDictionary(p => p.Name, p => ReadValue(p.Value), StringComparer.Ordinal);
}
