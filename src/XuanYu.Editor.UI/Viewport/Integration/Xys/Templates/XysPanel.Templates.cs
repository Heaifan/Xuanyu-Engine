using Avalonia.Controls;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private JsonObject Template(JsonObject root) => XysResourceEdits.Resource(root, "templates", _resource);
    private JsonObject Member(JsonObject root) => XysResourceEdits.Find(Template(root)["members"]!.AsArray(), _field);
    private static string DisplayJson(JsonNode? value) => value is JsonValue v && v.TryGetValue<string>(out var text) ? text : value?.ToJsonString() ?? "null";
    private void RefreshTemplateRows(JsonObject selected)
    {
        var definition = _document.Package.Templates[_resource];
        _rows.Children.Add(Hint($"{(definition.Members.Count == 0 ? "基础实体" : "复合实体")} · {definition.Components.Count} 组件 · {definition.Members.Count} 直接成员"));
        AddTemplateTabs();
        if (_mode == 4) { _field = _v2Field = ""; ShowInstantiationPreview(definition); return; }
        if (_mode == 2 && !definition.Components.Any(c => c.Component.Schema.Id == _field) ||
            _mode == 3 && !definition.Members.Any(m => m.Id == _field)) _field = _v2Field = "";
        if (_mode == 2 && _field.Length > 0 && !definition.Components.Single(c => c.Component.Schema.Id == _field).Component.Fields.ContainsKey(_v2Field)) _v2Field = "";
        if (_mode == 2) ShowComponentNodes(definition); else ShowMemberNodes(definition);
    }
    private void AddTemplateTabs()
    {
        var bar = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 2 };
        string[] labels = ["定义", "组合结构", "实例预览"];
        for (int i = 0; i < labels.Length; i++)
        { int mode = i + 2; var button = Command(labels[i], () => SelectMode(mode)); TopToolRow.Paint(button, _mode == mode); bar.Children.Add(button); }
        _rows.Children.Add(bar);
    }
    private void SelectDefinitionNode(string field)
    { _field = field; _v2Field = ""; if (_mode == 3) RefreshResources(); RefreshInspector(Root); NavigateSource(); }
    private void ShowComponentNodes(XysTemplate definition)
    {
        _rows.Children.Add(Actions(("+ 添加组件", "挂载组件", AddTemplateComponent), ("−", "移除组件", RemoveTemplateComponent),
            ("↑", "上移组件", () => MoveTemplateComponent(-1)), ("↓", "下移组件", () => MoveTemplateComponent(1))));
        var children = definition.Components.Select(use =>
        {
            string id = use.Component.Schema.Id;
            return new EntityTreeNode(id, use.Component.Name, "Types/data", () => SelectDefinitionNode(id),
                BuildV2Fields(use),
                () => new ContextMenu { ItemsSource = new[] { Menu("移除组件", () => { _field = id; RemoveTemplateComponent(); }) } });
        }).ToArray();
        AddEntityTree(new("", definition.Name, "Types/data", () => SelectDefinitionNode(""), children), _v2Field.Length > 0 ? _field + "/" + _v2Field : _field);
    }
    private void ShowMemberNodes(XysTemplate definition)
    {
        _rows.Children.Add(Actions(("+ 添加成员", "添加成员", () => EditMember(true)), ("✎", "编辑成员", () => EditMember(false)),
            ("▣", "复制成员", CopyTemplateMember), ("↑", "上移", () => MoveTemplateMember(-1)), ("↓", "下移", () => MoveTemplateMember(1)), ("−", "移除成员", RemoveTemplateMember)));
        _rows.Children.Add(Hint($"展开实体 {definition.EntityCount}（含根及组织节点）"));
        AddEntityTree(BuildDefinitionTree(definition), _field);
        _rows.Children.Add(Hint("批量添加会创建独立成员引用。嵌套来源节点可查看，直接成员可覆盖。"));
    }
}