using System.Text.Json;

namespace XuanYu.Runtime;

// JsonElement.Clone 保证预约及历史快照不依赖外部可变文档。
public sealed record XyrWorkflowEvent(string EventType, JsonElement Payload)
{
    internal static XyrWorkflowEvent Parse(string type, string payload)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        using var document = ParsePayload(payload);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("事件载荷必须为 JSON 对象。");
        return new(type, document.RootElement.Clone());
    }

    private static JsonDocument ParsePayload(string payload)
    {
        try { return JsonDocument.Parse(payload); }
        catch (JsonException error) { throw new ArgumentException("事件载荷 JSON 无效。", error); }
    }
}