using System.Globalization;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylObjectEditDocument
{
    private XylExperimentObjects _objects = new();
    public string Source => XylExperimentJson.SerializeObjects(_objects);
    public void ApplySource(string source) => Change(() => _objects = XylExperimentJson.ApplyObjectSource(source, _objects));
    public IReadOnlyCollection<XylExperimentObject> Objects => _objects.Objects;
    public XylExperimentObject Get(Guid id) => _objects.Get(id);
    public XylExperimentProperty GetProperty(Guid id, Guid property) => Get(id).Properties.First(p => p.Id == property);

    public void AddDefinition(XylExperimentObject item) => Change(() => _objects.Add(item));

    public Guid AddObject()
    {
        var id = Guid.NewGuid();
        AddDefinition(new(id, NextName("对象", Objects.Select(o => o.Name)), []));
        return id;
    }
    public Guid AddProperty(Guid id)
    {
        var obj = Get(id); var property = Guid.NewGuid();
        var name = NextName("属性", obj.Properties.Select(p => p.Name));
        Replace(obj with { Properties = [..obj.Properties, new(property, name, XylValue.FromNumber(0))] });
        return property;
    }
    public void RemoveObject(Guid id) => Change(() => _objects.Remove(id));
    public void RemoveProperty(Guid id, Guid property)
    {
        var obj = Get(id);
        Replace(obj with { Properties = obj.Properties.Where(p => p.Id != property).ToArray() });
    }
    public void Rename(Guid id, string name) => Replace(Get(id) with { Name = name });
    public void Describe(Guid id, string description) => Replace(Get(id) with { Description = description });
    public void EditProperty(Guid id, Guid property, Func<XylExperimentProperty, XylExperimentProperty> edit)
    {
        var obj = Get(id); var next = edit(GetProperty(id, property));
        Replace(obj with { Properties = obj.Properties.Select(p => p.Id == property ? next : p).ToArray() });
    }
    public void SetValue(Guid id, Guid property, string text) => EditProperty(id, property,
        p => p with { Value = Parse(text, p.Value.IsBoolean) });
    public void SetType(Guid id, Guid property, bool boolean) => EditProperty(id, property, p =>
        p.Value.IsBoolean == boolean ? p : p with
        { Value = boolean ? XylValue.FromBoolean(false) : XylValue.FromNumber(0) });

    private static XylValue Parse(string text, bool boolean)
    {
        if (boolean && bool.TryParse(text, out var flag)) return XylValue.FromBoolean(flag);
        if (!boolean && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            return XylValue.FromNumber(number);
        throw new FormatException(boolean ? "布尔值必须为 true 或 false。" : "请输入有限数值。");
    }
    private static string NextName(string prefix, IEnumerable<string> names)
    {
        var used = names.ToHashSet(StringComparer.Ordinal);
        int i = 1;
        while (used.Contains(prefix + i.ToString("D2"))) i++;
        return prefix + i.ToString("D2");
    }
}