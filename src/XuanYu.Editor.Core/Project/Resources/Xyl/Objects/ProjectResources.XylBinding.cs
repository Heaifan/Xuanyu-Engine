using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xya;

public sealed record XylBoundField(Guid Id, string Component, string Name, string DefinitionId, string Type,
    string Display, string Unit, string Description, XylValue? Value);

public sealed partial class ProjectResources
{
    public IReadOnlyList<XylBoundField> ReadXylBoundFields(Guid templateId)
    {
        var source = ResolveXysDocument(templateId) ?? throw new InvalidDataException($"缺少 XYS 实体模板：{templateId:D}");
        if (source.Kind != "template") throw new InvalidDataException("XYL 对象只能绑定 XYS 实体模板。");
        var package = AssembleXysTemplate(templateId);
        var template = package.Templates[source.Id];
        var result = new List<XylBoundField>();
        var metadata = package.Source.GetProperty("properties").EnumerateArray()
            .ToDictionary(p => p.GetProperty("id").GetString()!, StringComparer.Ordinal);
        foreach (var use in template.Components)
        foreach (var field in use.Component.Fields.Values)
        {
            var value = use.Values.TryGetValue(field.Id, out var current) ? current : field.DefaultValue;
            var data = metadata[field.Id];
            string unit = data.TryGetProperty("unit", out var u) ? u.GetString() ?? "" : "";
            string description = data.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "";
            // Definition IDs are stable across asset rename/move, and the component disambiguates shared fields.
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(use.Component.Schema.Id + "\n" + field.Id));
            var id = new Guid(bytes.AsSpan(0, 16));
            result.Add(new(id, use.Component.Name + " · " + use.Component.Schema.Id, field.Name, field.Id,
                field.Type.ValueType.Name, FormatBoundValue(value), unit, description, ToXylValue(value)));
        }
        return result;
    }

    private XylExperimentObject ResolveXylObject(XylExperimentObject item)
    {
        if (item.XysTemplateId is not Guid id) return item;
        var fields = ReadXylBoundFields(id);
        var supported = fields.Where(f => f.Value.HasValue).ToArray();
        var properties = supported.Select(f => new XylExperimentProperty(f.Id,
            supported.Count(other => other.Name == f.Name) == 1 ? f.Name : f.Component + "/" + f.DefinitionId,
            f.Value!.Value, f.Unit, f.Description)).ToArray();
        return item with { Properties = properties };
    }

    private static string FormatBoundValue(object? value) => value is null ? "null" :
        value is IFormattable formattable ? formattable.ToString(null, CultureInfo.InvariantCulture) :
        value is string text ? text : JsonSerializer.Serialize(value, new JsonSerializerOptions { IncludeFields = true });

    private static XylValue? ToXylValue(object? value) => value switch
    {
        bool b => XylValue.FromBoolean(b),
        byte v => XylValue.FromNumber(v), sbyte v => XylValue.FromNumber(v),
        short v => XylValue.FromNumber(v), ushort v => XylValue.FromNumber(v),
        int v => XylValue.FromNumber(v), uint v => XylValue.FromNumber(v),
        long v when v >= -9007199254740992L && v <= 9007199254740992L => XylValue.FromNumber(v),
        ulong v when v <= 9007199254740992UL => XylValue.FromNumber(v),
        float v when float.IsFinite(v) => XylValue.FromNumber(v),
        double v when double.IsFinite(v) => XylValue.FromNumber(v),
        _ => null
    };

    private static string SerializeXylAsset(XylExperimentObject item) =>
        XylExperimentJson.SerializeObject(item.XysTemplateId.HasValue ? item with { Properties = [] } : item);
}