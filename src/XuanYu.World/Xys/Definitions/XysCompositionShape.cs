using System.Text.Json;

namespace XuanYu.World.Xys;

internal static class XysCompositionShape
{
    public static void Validate(JsonElement root, IReadOnlyDictionary<string, XysComponent> components)
    {
        var relations = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in XysJson.Array(root.GetProperty("relationTypes")))
        {
            XysJson.Shape(node, "id name description", "id name");
            _ = XysJson.Name(node.GetProperty("name"));
            RequireUnique(relations, XysJson.Id(node.GetProperty("id"), "rel."));
        }
        foreach (var template in XysJson.Array(root.GetProperty("templates")))
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var relation in XysJson.OptionalArray(template, "relations"))
            {
                XysJson.Shape(relation, "id type from to", "id type from to");
                RequireUnique(ids, XysJson.Id(relation.GetProperty("id")));
                if (!relations.Contains(XysJson.Id(relation.GetProperty("type"), "rel.")))
                    throw new InvalidDataException("未知关系类型。");
                ValidatePaths(relation);
            }
            ids.Clear();
            foreach (var binding in XysJson.OptionalArray(template, "bindings"))
            {
                XysJson.Shape(binding, "id from component field to", "id from component field to");
                RequireUnique(ids, XysJson.Id(binding.GetProperty("id")));
                var component = components[XysJson.Id(binding.GetProperty("component"), "cmp.")];
                _ = component.Fields[XysJson.Id(binding.GetProperty("field"))];
                ValidatePaths(binding);
            }
        }
    }

    private static void ValidatePaths(JsonElement node)
    {
        foreach (string key in new[] { "from", "to" })
            foreach (var part in XysJson.Array(node.GetProperty(key)))
            {
                XysJson.Shape(part, "slot index", "slot index");
                _ = XysJson.Id(part.GetProperty("slot"));
                if (part.GetProperty("index").GetInt32() < 0) throw new InvalidDataException("成员索引不能为负。");
            }
    }

    private static void RequireUnique(HashSet<string> ids, string id)
    {
        if (!ids.Add(id)) throw new InvalidDataException($"重复 ID：{id}");
    }
}