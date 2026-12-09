using System.Text.Encodings.Web;
using System.Text.Json;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed record XylExperimentNodePosition(bool Model, Guid Id, double X, double Y);
public sealed record XylExperimentLayout(bool Nodes, int Mode, double TableRatio, double GraphRatio,
    XylExperimentNodePosition[] Positions)
{
    public static XylExperimentLayout Default => new(false, 0, .4, .7, []);
}

public sealed record XylExperimentAsset(XylExperimentSessionState Configuration, XylExperimentLayout Layout,
    XylExperimentResult? Result = null, XylExperimentSessionState? ResultConfiguration = null,
    XylExperimentRecordInfo? ActiveRecord = null, XylExperimentRecord[]? History = null);

public static partial class XylExperimentAssetJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Serialize(XylExperimentAsset asset) => JsonSerializer.Serialize(new
    {
        version = 1,
        kind = "experiment",
        configuration = JsonSerializer.Deserialize<JsonElement>(XylExperimentConfigurationJson.Serialize(asset.Configuration)),
        layout = asset.Layout,
        result = asset.Result is null ? (JsonElement?)null : XylExperimentConfigurationJson.WriteResult(asset.Result),
        resultConfiguration = asset.ResultConfiguration is null ? (JsonElement?)null :
            JsonSerializer.Deserialize<JsonElement>(XylExperimentConfigurationJson.Serialize(asset.ResultConfiguration)),
        activeRecord = asset.ActiveRecord,
        history = (asset.History ?? []).Select(WriteHistoryRecord)
    }, Options);

    public static XylExperimentAsset Deserialize(string source)
    {
        using var document = JsonDocument.Parse(source);
        var root = document.RootElement;
        if (root.GetProperty("version").GetInt32() != 1 || root.GetProperty("kind").GetString() != "experiment")
            throw new JsonException("不支持的实验资产协议。");
        var state = XylExperimentConfigurationJson.Deserialize(root.GetProperty("configuration").GetRawText());
        var layout = root.GetProperty("layout").Deserialize<XylExperimentLayout>(Options)
            ?? throw new JsonException("实验布局为空。");
        ValidateLayout(state, layout);
        var runState = root.TryGetProperty("resultConfiguration", out var snapshot) && snapshot.ValueKind != JsonValueKind.Null
            ? XylExperimentConfigurationJson.Deserialize(snapshot.GetRawText()) : null;
        var result = root.TryGetProperty("result", out var run) && run.ValueKind != JsonValueKind.Null
            ? XylExperimentConfigurationJson.ReadResult(run, runState ?? state) : null;
        if (result is null && runState is not null) throw new JsonException("缺少对应实验结果。");
        return ReadHistory(root, new(state, layout, result, runState));
    }

    private static void ValidateLayout(XylExperimentSessionState state, XylExperimentLayout layout)
    {
        if (layout.Mode is < 0 or > 2 || !(layout.TableRatio > 0 && layout.TableRatio < 1) ||
            !(layout.GraphRatio > 0 && layout.GraphRatio < 1) || layout.Positions is null)
            throw new JsonException("无效实验工作区布局。");
        var valid = state.Objects.Select(o => (false, o.Object.Id))
            .Concat(state.Models.Select(m => (true, m.InstanceId))).ToHashSet();
        var seen = new HashSet<(bool, Guid)>();
        foreach (var p in layout.Positions)
            if (p is null || !double.IsFinite(p.X) || !double.IsFinite(p.Y) ||
                !valid.Contains((p.Model, p.Id)) || !seen.Add((p.Model, p.Id)))
                throw new JsonException("实验节点布局包含无效或重复节点。");
    }
}