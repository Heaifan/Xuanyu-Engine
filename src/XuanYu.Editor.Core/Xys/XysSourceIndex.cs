using System.Text;
using System.Text.Json;

namespace XuanYu.Editor.Xys;

public static class XysSourceIndex
{
    // 调用方传入已通过 XysPackage 校验的源码；位置以 TextBox 的 UTF-16 索引返回。
    public static (int Start, int Length)? Find(string source, string section, string resourceId, string fieldId = "", string collection = "")
    {
        byte[] bytes = Encoding.UTF8.GetBytes(source);
        if (FindItem(bytes, section, resourceId) is not { } resource) return null;
        int offset = resource.Start, length = resource.Length;
        string identity = collection == "components" ? "ref" : "id";
        if (fieldId.Length > 0)
        {
            var data = bytes.AsSpan(offset, length);
            var field = collection.Length == 0 ? FindItem(data, "fields", fieldId) ?? FindItem(data, "members", fieldId) : FindItem(data, collection, fieldId, identity);
            if (field is not { } entry) return null;
            offset += entry.Start; length = entry.Length;
        }
        var id = IdRange(bytes.AsSpan(offset, length), fieldId.Length == 0 ? "id" : identity);
        int start = offset + id.Start;
        return (Encoding.UTF8.GetCharCount(bytes.AsSpan(0, start)),
            Encoding.UTF8.GetCharCount(bytes.AsSpan(start, id.Length)));
    }

    private static (int Start, int Length)? FindItem(ReadOnlySpan<byte> source, string key, string id, string identity = "id")
    {
        var reader = new Utf8JsonReader(source); reader.Read();
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            bool match = reader.ValueTextEquals(key); reader.Read();
            if (!match) { reader.Skip(); continue; }
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                int start = (int)reader.TokenStartIndex;
                using var item = JsonDocument.ParseValue(ref reader);
                if (item.RootElement.GetProperty(identity).GetString() == id)
                    return (start, (int)reader.BytesConsumed - start);
            }
            return null;
        }
        return null;
    }

    private static (int Start, int Length) IdRange(ReadOnlySpan<byte> source, string identity)
    {
        var reader = new Utf8JsonReader(source); reader.Read();
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            int start = (int)reader.TokenStartIndex;
            bool match = reader.ValueTextEquals(identity); reader.Read();
            if (match) return (start, (int)reader.BytesConsumed - start);
            reader.Skip();
        }
        throw new InvalidOperationException("已校验的资源缺少 ID。");
    }
}