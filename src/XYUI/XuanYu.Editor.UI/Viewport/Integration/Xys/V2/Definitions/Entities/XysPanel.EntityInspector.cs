using Avalonia;
using Avalonia.Controls;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private StackPanel EntityInspectorCard(string title, string key)
    {
        var body = new StackPanel { Spacing = EditorSpacing.InspectorRowGap, Margin = new Thickness(EditorSpacing.InspectorPadding) };
        var card = PropertyCard(title, key, body); card.Margin = new Thickness(0, EditorSpacing.InspectorGroupGap - 2 * EditorSpacing.Xs, 0, 0); _inspector.Children.Add(card); return body;
    }
    private void InspectEntityRoot(XysTemplate definition)
    {
        _inspector.Children.Add(EntityInspectorHead(definition.Name, "实体模板", definition));
        var body = EntityInspectorCard("实体根节点", "entity.root");
        body.Children.Add(PropertyFormRow("名称", MemberInput(definition.Name, text => Commit(r => Template(r)["name"] = text)), 74, 12));
        body.Children.Add(PropertyFormRow("资源 ID", ReadOnlyValue(definition.Id), 74, 12));
        body.Children.Add(PropertyFormRow("实体类型", ReadOnlyValue(definition.Members.Count == 0 ? "基础实体" : "复合实体"), 74, 12));
        body.Children.Add(PropertyFormRow("组件 / 成员", ReadOnlyValue($"{definition.Components.Count} / {definition.Members.Count}"), 74, 12));
        EntityInspectorCard("表现资产", "entity.asset").Children.Add(AssetPreview(definition.Representation));
    }
    private void InspectEntityDefinition(JsonObject root, JsonObject template, XysTemplate definition)
    {
        var use = definition.Components.Single(c => c.Component.Schema.Id == _field);
        string component = use.Component.Schema.Id;
        if (_v2Field.Length == 0)
        {
            _inspector.Children.Add(ComponentInspectorHead(use.Component.Name, "组件引用", "Types/data"));
            var body = EntityInspectorCard("组件信息", "entity.component");
            body.Children.Add(PropertyFormRow("组件名称", ReadOnlyValue(use.Component.Name), 74, 12));
            body.Children.Add(PropertyFormRow("组件 ID", ReadOnlyValue(component), 74, 12));
            body.Children.Add(PropertyFormRow("属性引用", ReadOnlyValue(use.Component.Fields.Count.ToString()), 74, 12));
            body.Children.Add(LabeledCommand("打开组件来源", "M6 3 H13 V10 M13 3 L6 10 M9 13 H3 V7", OpenEntityComponent));
            body.Children.Add(LabeledCommand("移除组件", "M3 7 H13 V9 H3 Z", RemoveTemplateComponent));
            AddEntityContext(definition); return;
        }
        string id = _v2Field;
        var (field, inherited, value, overridden) = V2FieldValues(root, template, null, component, id);
        bool structured = EntityCustomType(root, field)?["fields"] is JsonArray;
        _inspector.Children.Add(ComponentInspectorHead(ResourceName(field), structured ? "结构体属性" : "实体属性", "Nodes/file"));
        var form = EntityInspectorCard(structured ? "成员字段" : "当前模板属性", "entity.field");
        if (!structured) form.Children.Add(PropertyFormRow("数据类型", ReadOnlyValue(DisplayJson(field["type"])), 74, 12));
        if (!structured) form.Children.Add(PropertyFormRow("继承值", ReadOnlyValue(EntityValueText(root, field, inherited)), 74, 12));
        var input = EntityValueEditor(root, field, value, v => SetTemplateValue(component, id, v, false, false));
        form.Children.Add(structured ? input : PropertyFormRow(overridden ? "覆盖值" : "当前值", input, 74, 12));
        form.Children.Add(PropertyFormRow("来源", ReadOnlyValue(use.Component.Name + (overridden ? " / 覆盖" : " / 继承")), 74, 12));
        var tools = new WrapPanel { Margin = new Thickness(0, EditorSpacing.InspectorGroupGap - 2 * EditorSpacing.Xs, 0, 0) };
        var reset = LabeledCommand("恢复继承值", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", () =>
        { if (overridden) SetTemplateValue(component, id, null, true, false); else Status("当前值已继承组件。"); });
        reset.Margin = new Thickness(0,0,EditorSpacing.Sm,EditorSpacing.Xs); tools.Children.Add(reset);
        tools.Children.Add(LabeledCommand("打开属性来源", "M6 3 H13 V10 M13 3 L6 10 M9 13 H3 V7", () => SelectResource("properties", id, 0)));
        _inspector.Children.Add(tools); AddEntityContext(definition);
    }
    private void AddEntityContext(XysTemplate definition)
    {
        var body = EntityInspectorCard("实体根节点", "entity.context");
        body.Children.Add(PropertyFormRow("名称", ReadOnlyValue(definition.Name), 74, 12));
        body.Children.Add(PropertyFormRow("资源 ID", ReadOnlyValue(definition.Id), 74, 12));
        EntityInspectorCard("表现资产", "entity.asset").Children.Add(AssetPreview(definition.Representation));
    }
}