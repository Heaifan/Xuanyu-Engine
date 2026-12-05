using System.Collections.Immutable;
using System.Globalization;
using System.Numerics;
using System.Text.Json;

namespace XuanYu.World.Xys;

internal static class XysSceneValueCodec
{
    public static JsonElement Encode(object? value) => JsonSerializer.SerializeToElement(Normalize(value));

    private static object? Normalize(object? value) => value switch
    {
        long n => n.ToString(CultureInfo.InvariantCulture),
        ulong n => n.ToString(CultureInfo.InvariantCulture),
        Vector2 v => new[] { v.X, v.Y },
        Vector3 v => new[] { v.X, v.Y, v.Z },
        Vector4 v => new[] { v.X, v.Y, v.Z, v.W },
        Quaternion q => new[] { q.X, q.Y, q.Z, q.W },
        ImmutableArray<object?> items => items.Select(Normalize).ToArray(),
        ImmutableDictionary<string, object?> fields => fields.ToDictionary(p => p.Key, p => Normalize(p.Value)),
        XysOptional { HasValue: false } => null,
        XysOptional item => Normalize(item.Value) ??
            throw new InvalidOperationException("XYS 协议不能区分有值但为 null 的 Optional。"),
        _ => value
    };
}