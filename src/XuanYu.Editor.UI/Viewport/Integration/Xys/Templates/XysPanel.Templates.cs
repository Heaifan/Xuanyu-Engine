using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private JsonObject Template(JsonObject root) => XysResourceEdits.Resource(root, "templates", _resource);
    private JsonObject Member(JsonObject root) => XysResourceEdits.Find(Template(root)["members"]!.AsArray(), _field);
    private static string DisplayJson(JsonNode? value) => value is JsonValue v && v.TryGetValue<string>(out var text)
        ? text : value?.ToJsonString() ?? "null";

    private void RefreshTemplateRows(JsonObject selected)
    {
        var definition = _document.Package.Templates[_resource];
        if (_mode == 4) { ShowInstantiationPreview(definition); return; }
        if (_mode == 2 && !definition.Components.Any(c => c.Component.Schema.Id == _field) ||
            _mode == 3 && !definition.Members.Any(m => m.Id == _field)) _field = "";
        if (_mode == 2) ShowComponentNodes(definition); else ShowMemberNodes(definition);
    }
    private void SelectDefinitionNode(string field)
    {
        _field = field; RefreshInspector(Root); NavigateSource();
    }
    private void ShowComponentNodes(XysTemplate definition)
    {
        _rows.Children.Add(Actions(("+ 组件", "挂载组件", AddTemplateComponent), ("−", "移除组件", RemoveTemplateComponent),
            ("↑", "上移组件", () => MoveTemplateComponent(-1)), ("↓", "下移组件", () => MoveTemplateComponent(1))));
        var children = definition.Components.Select(use =>
        {
            string id = use.Component.Schema.Id;
            return new EntityTreeNode(id, use.Component.Name, "Types/data", () => SelectDefinitionNode(id), [],
                () => new ContextMenu { ItemsSource = new[] { Menu("移除组件", () => { _field = id; RemoveTemplateComponent(); }) } });
        }).ToArray();
        AddEntityTree(new("", definition.Name, "Types/data", () => SelectDefinitionNode(""), children), _field);
        _rows.Children.Add(Command("编辑组成成员 →", () => SelectMode(3)));
    }
    private void ShowMemberNodes(XysTemplate definition)
    {
        _rows.Children.Add(Actions(("+ 成员", "添加成员", () => EditMember(true)), ("✎", "编辑成员", () => EditMember(false)),
            ("▣", "复制成员", CopyTemplateMember), ("↑", "上移", () => MoveTemplateMember(-1)),
            ("↓", "下移", () => MoveTemplateMember(1)), ("−", "移除成员", RemoveTemplateMember)));
        _rows.Children.Add(Hint($"展开实体 {definition.EntityCount}"));
        AddEntityTree(BuildDefinitionTree(definition), _field);
        _rows.Children.Add(Command("编辑根组件 →", () => SelectMode(2)));
    }
}