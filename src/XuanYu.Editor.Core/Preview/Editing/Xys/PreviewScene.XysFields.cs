using System.Text.Json;
using XuanYu.World.Xys;

namespace XuanYu.Editor.Preview;

public sealed partial class PreviewScene
{
    public string? EditXysField(Guid id, XysComponent component, XysField field, string source)
    {
        object? next;
        JsonElement normalized;
        try
        {
            using var json = JsonDocument.Parse(source);
            next = field.Type.Read(json.RootElement);
            normalized = XysSceneValueCodec.Encode(next);
        }
        catch (Exception error) when (error is JsonException or InvalidDataException or
            InvalidOperationException or FormatException or OverflowException or
            KeyNotFoundException or ArgumentException)
        {
            return $"属性值无效：{error.Message}";
        }

        object? before = World.ReadXysField(id, component, field);
        if (JsonElement.DeepEquals(XysSceneValueCodec.Encode(before), normalized))
            return null;
        World.WriteXysField(id, component, field, next);
        RecordEdit(() => World.WriteXysField(id, component, field, before),
            () => World.WriteXysField(id, component, field, next));
        Publish();
        return null;
    }
}