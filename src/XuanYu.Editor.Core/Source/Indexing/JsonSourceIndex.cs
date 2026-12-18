using System.Text;
using System.Text.Json;

namespace XuanYu.Editor.Source;

public sealed record JsonSourceRange(string[] Path, int Start, int Length, string? Scalar);

public sealed class JsonSourceIndex
{
    private readonly List<JsonSourceRange> _ranges = [];
    private readonly byte[] _bytes;
    private readonly string _source;
    private int _byteOffset, _charOffset;
    public JsonSourceIndex(string source)
    {
        _source = source; _bytes = Encoding.UTF8.GetBytes(source);
        var reader = new Utf8JsonReader(_bytes); reader.Read(); Read(ref reader, [], (int)reader.TokenStartIndex);
    }
    public JsonSourceRange? Find(params string[] path) => _ranges.FirstOrDefault(r => r.Path.SequenceEqual(path));
    public JsonSourceRange? At(int caret) => _ranges.Where(r => r.Start <= caret && caret <= r.Start + r.Length)
        .OrderByDescending(r => r.Path.Length).FirstOrDefault();
    public string? Identity(string[] path, string key = "id") => Find([..path, key])?.Scalar;
    public string[]? Item(string[] collection, string identity, string key = "id", bool ignoreCase = false)
    {
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return _ranges.FirstOrDefault(r => r.Path.Length == collection.Length + 2 &&
            r.Path.Take(collection.Length).SequenceEqual(collection) && r.Path[^1] == key &&
            string.Equals(r.Scalar, identity, comparison))?.Path[..^1];
    }
    public JsonSourceRange? Changed(JsonSourceIndex previous, string[] anchor)
    {
        var changed = _ranges.Where(r => r.Path.Length > anchor.Length && r.Scalar is not null &&
            r.Path.Take(anchor.Length).SequenceEqual(anchor) && previous.Find(r.Path)?.Scalar != r.Scalar).Take(2).ToArray();
        return changed.Length == 1 ? changed[0] : null;
    }
    private void Read(ref Utf8JsonReader reader, string[] path, int start)
    {
        int first = CharacterOffset(start); string? scalar = null;
        switch (reader.TokenType)
        {
            case JsonTokenType.StartObject:
                while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
                {
                    string key = reader.GetString()!; int property = (int)reader.TokenStartIndex;
                    reader.Read(); Read(ref reader, [..path, key], property);
                }
                break;
            case JsonTokenType.StartArray:
                int i = 0;
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                    Read(ref reader, [..path, (i++).ToString(System.Globalization.CultureInfo.InvariantCulture)], (int)reader.TokenStartIndex);
                break;
            default:
                scalar = reader.TokenType == JsonTokenType.String ? reader.GetString() : Encoding.UTF8.GetString(reader.ValueSpan);
                break;
        }
        int last = CharacterOffset((int)reader.BytesConsumed);
        _ranges.Add(new(path, first, last - first, scalar));
    }
    private int CharacterOffset(int offset)
    {
        _charOffset += Encoding.UTF8.GetCharCount(_bytes.AsSpan(_byteOffset, offset - _byteOffset));
        _byteOffset = offset; return _charOffset;
    }
    public string Text(JsonSourceRange range) => _source.Substring(range.Start, range.Length);
}