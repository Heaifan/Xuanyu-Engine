using System.Globalization;
using System.Numerics;
using System.Text.Json;

namespace XuanYu.World.Xys;

internal static class XysPrimitiveTypes
{
    public static XysType? Find(string name) => name switch
    {
        "Bool" => new XysType<bool>(v => v.GetBoolean()),
        "Int8" => new XysType<sbyte>(v => v.GetSByte()),
        "UInt8" => new XysType<byte>(v => v.GetByte()),
        "Int16" => new XysType<short>(v => v.GetInt16()),
        "UInt16" => new XysType<ushort>(v => v.GetUInt16()),
        "Int32" => new XysType<int>(v => v.GetInt32()),
        "UInt32" => new XysType<uint>(v => v.GetUInt32()),
        "Int64" => new XysType<long>(v => long.Parse(XysJson.Text(v), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture)),
        "UInt64" => new XysType<ulong>(v => ulong.Parse(XysJson.Text(v), NumberStyles.None, CultureInfo.InvariantCulture)),
        "Float32" => new XysType<float>(Single),
        "Float64" => new XysType<double>(Double),
        "String" => new XysType<string>(XysJson.Text),
        "Guid" => new XysType<Guid>(v => v.GetGuid()),
        "EntityRef" or "AssetRef" => new XysType<Guid?>(v => v.ValueKind == JsonValueKind.Null ? null : v.GetGuid()),
        "TemplateRef" => new XysType<string?>(v => v.ValueKind == JsonValueKind.Null ? null : XysJson.Id(v, "tpl.")),
        "Vector2" => new XysType<Vector2>(v => { var a = Vector(v, 2); return new(a[0], a[1]); }),
        "Vector3" => new XysType<Vector3>(v => { var a = Vector(v, 3); return new(a[0], a[1], a[2]); }),
        "Vector4" => new XysType<Vector4>(v => { var a = Vector(v, 4); return new(a[0], a[1], a[2], a[3]); }),
        "Quaternion" => new XysType<Quaternion>(v => { var a = Vector(v, 4); return new(a[0], a[1], a[2], a[3]); }),
        _ => null
    };

    private static float Single(JsonElement value) => value.GetSingle() is var v && float.IsFinite(v)
        ? v : throw new InvalidDataException("Float32 必须为有限值。");
    private static double Double(JsonElement value) => value.GetDouble() is var v && double.IsFinite(v)
        ? v : throw new InvalidDataException("Float64 必须为有限值。");

    private static float[] Vector(JsonElement value, int length)
    {
        if (value.GetArrayLength() != length) throw new InvalidDataException($"向量需要 {length} 个分量。");
        return value.EnumerateArray().Select(Single).ToArray();
    }
}