using Avalonia.Controls;
using System.Text.Json;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private const int PreviewEntityLimit = 10000;
    private static readonly JsonSerializerOptions PreviewJson = new() { IncludeFields = true };

    private void ShowInstantiationPreview(XysTemplate definition)
    {
        _rows.Children.Add(Command("生成 ECS 实例预览", GenerateInstancePreview));
        _rows.Children.Add(Hint($"预计 {definition.EntityCount} 个实体"));
        AddEntityTree(BuildDefinitionTree(definition), "");
    }
    private void GenerateInstancePreview() => Run(() =>
    {
        RequireValidSource();
        var package = _document.Package; var definition = package.Templates[_resource];
        if (definition.EntityCount > PreviewEntityLimit)
        { Status("实例数量超过交互预览上限（10,000）。"); return; }
        var world = new EcsWorld(); package.Register(world);
        var result = package.Instantiate(world, definition.Id);
        _rows.Children.Clear();
        _rows.Children.Add(Actions(("重新生成", "重新生成独立实例", GenerateInstancePreview),
            ("清除", "清除实例预览", () => Refresh(false))));
        _rows.Children.Add(Hint($"预计 {definition.EntityCount} · 实际 {world.Count} · 映射 {result.Instances.Count}"));
        var groups = result.Instances.Where(i => i.Parent.HasValue).ToLookup(i => i.Parent!.Value);
        var byId = result.Instances.ToDictionary(i => i.Entity);
        EntityTreeNode Build(XysInstance item)
        {
            var template = package.Templates[item.TemplateId];
            string label = item.Parent is { } parent
                ? package.Templates[byId[parent].TemplateId].Members.Single(m => m.Id == item.SlotId).Name + $" {item.SlotIndex + 1:D2}"
                : template.Name;
            return new(item.Guid.ToString(), label, "Types/data",
                () => ShowInstanceValues(package, world, item, label, byId), groups[item.Entity].Select(Build).ToArray());
        }
        var root = Build(result.Instances[0]);
        AddEntityTree(root, root.Key, world.Count <= 100); root.Select();
        string message = $"实例预览完成：{definition.Name} · {world.Count} 个实体";
        Console.WriteLine("[XYS/实例预览] " + message); Status(message);
    });
    private void ShowInstanceValues(XysPackage package, EcsWorld world, XysInstance item, string label,
        IReadOnlyDictionary<EntityId, XysInstance> byId)
    {
        _inspector.Children.Clear();
        var template = package.Templates[item.TemplateId];
        var header = InspectorSection(label);
        header.Children.Add(Property("来源模板", Hint(template.Name)));
        header.Children.Add(Property("模板 ID", Hint(item.TemplateId)));
        if (item.Parent is { } parent)
            header.Children.Add(Property("父实体", Hint(package.Templates[byId[parent].TemplateId].Name)));
        foreach (var component in package.Components.Values)
        {
            string id = component.Schema.Id;
            if (!world.HasDynamic(item.Entity, id)) continue;
            var detail = InspectorSection(component.Name);
            foreach (var field in component.Fields.Values)
            {
                var value = field.Type.Get(world, item.Entity, id, field.Id);
                detail.Children.Add(Property(field.Name, Hint(JsonSerializer.Serialize(value, PreviewJson))));
            }
        }
        var identity = InspectorSection("实例身份");
        identity.Children.Add(Property("GUID", Hint(item.Guid.ToString())));
        if (item.Parent is { } p && world.TryGetGuid(p, out var guid))
            identity.Children.Add(Property("父 GUID", Hint(guid.ToString())));
        identity.Children.Add(Property("槽位", Hint(item.SlotId is null ? "根实体" : $"{item.SlotId}[{item.SlotIndex}]")));
    }
}