using System.Text.Json;

namespace XuanYu.World.Xys;

public sealed record XysField(string Id, string Name, XysType Type, object? DefaultValue)
{
    internal static XysField Read(JsonElement node, XysTypeResolver resolver, string prefix = "")
    {
        XysJson.Shape(node, "id name type default description unit editor min max", "id name type default");
        string id = XysJson.Id(node.GetProperty("id"), prefix);
        string name = XysJson.Name(node.GetProperty("name"));
        XysType type = resolver.Resolve(node.GetProperty("type"));
        ValidateEditor(node);
        return new(id, name, type, type.Read(node.GetProperty("default")));
    }

    private static void ValidateEditor(JsonElement node)
    {
        if (node.TryGetProperty("unit", out var unit)) _ = XysJson.Text(unit);
        if (node.TryGetProperty("editor", out var editor) && XysJson.Text(editor) is not
            ("auto" or "number" or "slider" or "checkbox" or "select" or "text" or "multiline" or "color" or "asset" or "entity"))
            throw new InvalidDataException("未知属性控件。");
        double min = node.TryGetProperty("min", out var lo) ? lo.GetDouble() : double.NegativeInfinity;
        double max = node.TryGetProperty("max", out var hi) ? hi.GetDouble() : double.PositiveInfinity;
        if ((node.TryGetProperty("min", out _) && !double.IsFinite(min)) ||
            (node.TryGetProperty("max", out _) && !double.IsFinite(max)) || min > max)
            throw new InvalidDataException("无效属性控件范围。");
    }
}