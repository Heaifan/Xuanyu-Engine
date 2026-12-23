using System.Text.Encodings.Web;
using System.Text.Json;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public static partial class XylExperimentConfigurationJson
{
    public const int Version = 1;
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Serialize(XylExperimentSessionState state) => JsonSerializer.Serialize(new
    {
        version = Version,
        seed = state.Seed,
        repetitions = state.Repetitions,
        maxRuns = state.MaxRuns,
        objects = state.Objects.Select(WriteObject),
        models = state.Models.Select(WriteModel),
        inputs = state.Inputs.Select(WritePair)
    }, Options);

    public static XylExperimentSessionState Deserialize(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.GetProperty("version").GetInt32() != Version)
            throw new XylModelException("不支持的实验配置版本。");
        int seed = root.GetProperty("seed").GetInt32();
        int repetitions = root.GetProperty("repetitions").GetInt32();
        int maxRuns = root.GetProperty("maxRuns").GetInt32();
        if (repetitions <= 0 || maxRuns <= 0) throw new XylModelException("重复次数和预算必须为正整数。");
        var objects = ReadObjects(root);
        var models = ReadModels(root);
        var inputs = ReadInputs(root, objects, models);
        return new(objects, models, inputs, seed, repetitions, maxRuns);
    }

    private static object WriteObject(XylExperimentObjectMaterial item) => new
    {
        assetId = item.AssetId,
        source = JsonSerializer.Deserialize<JsonElement>(XylExperimentJson.SerializeObject(item.Object with { XysTemplateId = null }))
    };

    private static object WriteModel(XylExperimentModelEntry item) => new
    {
        assetId = item.AssetId,
        instanceId = item.InstanceId,
        name = item.Name,
        snapshot = XylExperimentModelSnapshotJson.Capture(item.Model)
    };

    private static object WritePair(KeyValuePair<XylExperimentPair, IReadOnlyDictionary<string, XylExperimentInput>> pair) => new
    {
        objectId = pair.Key.ObjectId,
        modelId = pair.Key.ModelId,
        parameters = pair.Value.ToDictionary(item => item.Key, item => WriteInput(item.Value), StringComparer.Ordinal)
    };
}