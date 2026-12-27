using Avalonia;
using Avalonia.Controls;
using System.Text.Json;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private static readonly JsonSerializerOptions PreviewJson = new() { IncludeFields = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private void InspectPreviewNode(JsonObject root, PreviewNode node, EcsWorld? world)
    {
        _inspector.Children.Clear(); var template = node.Template; var item = node.Instance;
        string path = node.Path.Length == 0 ? "\u6839\u5B9E\u4F53" : node.Path;
        _inspector.Children.Add(EntityInspectorHead(node.Label, item is null ? "\u6A21\u677F\u7ED3\u6784 \u00B7 \u5C1A\u672A\u751F\u6210" : "ECS \u5B9E\u4F8B \u00B7 " + path, template));
        var info = EntityInspectorCard(item is null ? "\u9884\u89C8\u51C6\u5907" : "\u5B9E\u4F8B\u4FE1\u606F", "preview.info");
        AddPreviewRow(info, "\u6765\u6E90\u6A21\u677F", template.Name);
        if (item is null)
        {
            AddPreviewRow(info, "\u9884\u8BA1\u5B9E\u4F53", $"{template.EntityCount}\uFF08\u542B\u6839\u8282\u70B9\uFF09");
            AddPreviewRow(info, "\u72B6\u6001", "\u5C1A\u672A\u751F\u6210");
            if (node.Member is not null) AddPreviewRow(info, "\u6210\u5458\u8DEF\u5F84", path);
            EntityInspectorCard("\u6700\u7EC8\u5C5E\u6027", "preview.waiting").Children.Add(Hint("\u751F\u6210 ECS \u9884\u89C8\u540E\u663E\u793A\u5B9E\u4F8B\u5B9E\u9645\u503C\u3002"));
            _inspector.Children.Add(PropertyNote("\u5F53\u524D\u4EC5\u5C55\u793A\u6A21\u677F\u5C55\u5F00\u7ED3\u6784\u3002"));
        }
        else
        {
            AddPreviewRow(info, "\u6210\u5458\u8DEF\u5F84", path);
            AddPreviewRow(info, "\u6210\u5458 ID", item.SlotId ?? "\u6839\u5B9E\u4F53");
            AddPreviewRow(info, "\u5B9E\u4F53\u7C7B\u578B", template.Members.Count == 0 ? "\u57FA\u7840\u5B9E\u4F53" : "\u590D\u5408\u5B9E\u4F53");
            AddPreviewComponents(root, world!, item, node.Member?.Components ?? template.Components);
            var identity = EntityInspectorCard("\u5B9E\u4F8B\u8EAB\u4EFD", "preview.identity");
            AddPreviewRow(identity, "GUID", item.Guid.ToString());
            if (item.Parent is { } parent && world!.TryGetGuid(parent, out var guid)) AddPreviewRow(identity, "\u7236 GUID", guid.ToString());
        }
        var tools = new WrapPanel { Margin = new Thickness(0,EditorSpacing.Lg,0,0) };
        if (node.Owner is not null)
        {
            var owner = LabeledCommand("\u7F16\u8F91\u6240\u5C5E\u6A21\u677F", "M6 3 H13 V10 M13 3 L6 10 M9 13 H3 V7", () => OpenPreviewOwner(node));
            owner.Margin = new Thickness(0,0,EditorSpacing.Sm,EditorSpacing.Xs); tools.Children.Add(owner);
        }
        tools.Children.Add(LabeledCommand("\u6253\u5F00\u6765\u6E90\u6A21\u677F", "M6 3 H13 V10 M13 3 L6 10 M9 13 H3 V7", () => OpenAssemblySource(template)));
        _inspector.Children.Add(tools);
    }
    private void AddPreviewComponents(JsonObject root, EcsWorld world, XysInstance item, IReadOnlyList<XysComponentUse> uses)
    {
        foreach (var use in uses)
        {
            var component = use.Component; string id = component.Schema.Id;
            if (!world.HasDynamic(item.Entity, id)) continue;
            var detail = EntityInspectorCard(component.Name + " \u00B7 \u6700\u7EC8\u503C", "preview.component/" + id);
            foreach (var field in component.Fields.Values)
            {
                var definition = XysResourceEdits.Resource(root, "properties", field.Id);
                var value = JsonSerializer.SerializeToNode(field.Type.Get(world, item.Entity, id, field.Id), PreviewJson);
                AddPreviewValue(detail, root, definition, value);
            }
            detail.Children.Add(Hint("\u5B9E\u9645\u503C\u6765\u81EA\u4E34\u65F6 ECS\uFF0C\u4E0D\u53EF\u7F16\u8F91\u3002"));
        }
        if (uses.Count == 0) EntityInspectorCard("\u6700\u7EC8\u5C5E\u6027", "preview.empty").Children.Add(Hint("\u6B64\u5B9E\u4F8B\u6CA1\u6709\u7EC4\u4EF6\u3002"));
    }
    private static void AddPreviewValue(StackPanel panel, JsonObject root, JsonObject field, JsonNode? value)
    {
        if (EntityCustomType(root, field)?["fields"] is JsonArray fields && value is JsonObject data)
        {
            var title = PropertyText(ResourceName(field) + " \u00B7 " + DisplayJson(field["type"]), 12, EditorTheme.TextMain, true);
            panel.Children.Add(title);
            var nested = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.Md,0,0,0) };
            foreach (var child in fields.OfType<JsonObject>()) AddPreviewValue(nested, root, child, StructFieldValue(data, child));
            panel.Children.Add(nested); return;
        }
        AddPreviewRow(panel, ResourceName(field), EntityValueText(root, field, value));
    }
    private static void AddPreviewRow(StackPanel panel, string label, string value)
    {
        var control = ReadOnlyValue(value); ToolTip.SetTip(control, value);
        panel.Children.Add(PropertyFormRow(label, control, 74, 12));
    }
}