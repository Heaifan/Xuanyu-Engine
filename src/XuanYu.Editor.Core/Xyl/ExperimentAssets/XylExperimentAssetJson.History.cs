using System.Text.Json;

namespace XuanYu.Editor.Xyl;

public static partial class XylExperimentAssetJson
{
    private static object WriteHistoryRecord(XylExperimentRecord record) => new
    {
        info = record.Info,
        configuration = JsonSerializer.Deserialize<JsonElement>(XylExperimentConfigurationJson.Serialize(record.Configuration)),
        result = XylExperimentConfigurationJson.WriteResult(record.Result)
    };

    private static XylExperimentAsset ReadHistory(JsonElement root, XylExperimentAsset asset)
    {
        var ids = new HashSet<Guid>();
        XylExperimentRecordInfo? active = null;
        if (root.TryGetProperty("activeRecord", out var info) && info.ValueKind != JsonValueKind.Null)
        {
            if (asset.Result is null) throw new JsonException("当前记录缺少实验结果。");
            active = ReadRecordInfo(info, ids);
        }
        var records = new List<XylExperimentRecord>();
        if (root.TryGetProperty("history", out var history))
            foreach (var item in history.EnumerateArray())
            {
                var metadata = ReadRecordInfo(item.GetProperty("info"), ids);
                var state = XylExperimentConfigurationJson.Deserialize(item.GetProperty("configuration").GetRawText());
                var result = XylExperimentConfigurationJson.ReadResult(item.GetProperty("result"), state);
                records.Add(new(metadata, state, result));
            }
        if (records.Count > 0 && asset.Result is null) throw new JsonException("存在历史记录但没有当前记录。");
        return asset with { ActiveRecord = active, History = records.ToArray() };
    }

    private static XylExperimentRecordInfo ReadRecordInfo(JsonElement source, HashSet<Guid> ids)
    {
        var info = source.Deserialize<XylExperimentRecordInfo>(Options) ?? throw new JsonException("实验记录为空。");
        if (info.Id == Guid.Empty || string.IsNullOrWhiteSpace(info.Name) || !ids.Add(info.Id))
            throw new JsonException("实验记录身份或名称无效。");
        return info;
    }
}