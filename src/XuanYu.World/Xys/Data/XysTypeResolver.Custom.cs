using System.Collections.Immutable;
using System.Text.Json;

namespace XuanYu.World.Xys;

internal sealed partial class XysTypeResolver
{
    private static XysType EnumType(JsonElement node)
    {
        XysJson.Shape(node, "id name kind members description", "id name kind members");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var values = new HashSet<int>();
        foreach (var member in XysJson.Array(node.GetProperty("members")))
        {
            XysJson.Shape(member, "id name value description", "id name value");
            _ = XysJson.Name(member.GetProperty("name"));
            if (!ids.Add(XysJson.Id(member.GetProperty("id"))) || !values.Add(member.GetProperty("value").GetInt32()))
                throw new InvalidDataException("枚举成员 ID 或值重复。");
        }
        return new XysType<string>(v => XysJson.Text(v) is var id && ids.Contains(id)
            ? id : throw new InvalidDataException($"未知枚举成员：{id}"));
    }

    private XysType StructType(JsonElement node)
    {
        XysJson.Shape(node, "id name kind fields description", "id name kind fields");
        var fields = XysJson.Array(node.GetProperty("fields")).Select(v => XysField.Read(v, this))
            .ToDictionary(f => f.Id, StringComparer.Ordinal);
        return new XysType<ImmutableDictionary<string, object?>>(v =>
        {
            var result = fields.ToImmutableDictionary(p => p.Key, p => p.Value.DefaultValue, StringComparer.Ordinal).ToBuilder();
            foreach (var p in XysJson.Properties(v)) result[p.Name] = fields[p.Name].Type.Read(p.Value);
            return result.ToImmutable();
        });
    }
}