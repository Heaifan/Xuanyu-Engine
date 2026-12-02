using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Text.Json.Nodes;
using XuanYu.Editor.Xys;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void RefreshTemplateInspector(JsonObject root, JsonObject template)
    {
        var definition = _document.Package.Templates[_resource];
        if (_field.Length == 0 || _mode == 4)
        {
            var panel = InspectorSection("根实体 · " + definition.Name);
            panel.Children.Add(Property("名称", Hint(definition.Name)));
            panel.Children.Add(Property("资源 ID", Hint(definition.Id)));
            panel.Children.Add(Command("重命名", () => ResourceName(_section, _resource)));
            var presentation = InspectorSection("表现资产");
            presentation.Children.Add(AssetPreview(definition.Representation));
            presentation.Children.Add(Command("绑定 / 修改 XYA 资产", EditRepresentation));
            if (definition.Representation is not null)
                presentation.Children.Add(Command("解除绑定", () => Commit(r => Template(r).Remove("representation"))));
            return;
        }
        if (_mode == 2)
        {
            var use = definition.Components.Single(c => c.Component.Schema.Id == _field);
            var fields = InspectorSection(use.Component.Name + " · 模板属性");
            fields.Children.Add(Hint("修改仅影响此模板，不改变组件默认值。"));
            AddValueRows(root, template, null, use, fields); return;
        }
        var member = definition.Members.Single(m => m.Id == _field);
        var node = Member(root); var source = _document.Package.Templates[member.TemplateId];
        var panelMember = InspectorSection("成员 · " + member.Name);
        panelMember.Children.Add(Property("名称", MemberInput(member.Name, text => Commit(r => Member(r)["name"] = text))));
        panelMember.Children.Add(Property("来源模板", Command(source.Name + " ↗", () => SelectResource("templates", source.Id, source.Members.Count == 0 ? 2 : 3))));
        panelMember.Children.Add(Property("数量", MemberInput(member.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
            text => Commit(r => Member(r)["count"] = int.Parse(text, System.Globalization.CultureInfo.InvariantCulture)))));
        panelMember.Children.Add(Property("每份展开", Hint(source.EntityCount.ToString())));
        panelMember.Children.Add(Command("编辑来源 / 名称 / 数量", () => EditMember(false)));
        panelMember.Children.Add(Command("+ 添加 / 恢复组件", () => AddMemberComponent(member)));
        foreach (var use in member.Components)
        {
            string id = use.Component.Schema.Id;
            var fields = InspectorSection(use.Component.Name + " · 成员属性");
            AddValueRows(root, template, node, use, fields);
            fields.Children.Add(Command("− 移除组件", () => ChangeMemberComponent(member, id, false)));
        }
    }
    private void AddMemberComponent(XysMember member) => Run(() =>
    {
        RequireValidSource(); ChooseComponent(member.Components.Select(c => c.Component.Schema.Id).ToHashSet(), id => ApplyMemberComponent(member, id, true));
    });
    private void ChangeMemberComponent(XysMember member, string id, bool add) => Run(() =>
    {
        RequireValidSource(); ShowForm("移除成员组件", Hint("仅影响该成员，不改变来源模板。"), () => ApplyMemberComponent(member, id, add));
    });
    private void ApplyMemberComponent(XysMember member, string id, bool add)
    {
        bool inherited = _document.Package.Templates[member.TemplateId].Components.Any(c => c.Component.Schema.Id == id);
        _document.Edit(root => XysTemplateEdits.ChangeMemberComponent(Member(root), id, inherited, add)); Refresh(true); AutoSave();
    }
    private void AddValueRows(JsonObject root, JsonObject template, JsonObject? member, XysComponentUse use, StackPanel panel)
    {
        string id = use.Component.Schema.Id;
        var component = XysResourceEdits.Resource(root, "components", id);
        var source = member is null ? template : XysResourceEdits.Resource(root, "templates", member["template"]!.GetValue<string>());
        var sourceUse = source["components"]!.AsArray().OfType<JsonObject>().FirstOrDefault(n => XysTemplateEdits.Ref(n) == id);
        var addedUse = (member?["overrides"]?["addComponents"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault(n => XysTemplateEdits.Ref(n) == id);
        var inheritedValues = (addedUse ?? sourceUse)?["values"] as JsonObject;
        var overrides = member is null ? inheritedValues : member["overrides"]?["values"]?[id] as JsonObject;
        foreach (var field in component["fields"]!.AsArray().OfType<JsonObject>())
        {
            string fieldId = XysResourceEdits.Id(field);
            bool overridden = overrides?.ContainsKey(fieldId) == true;
            var value = overridden ? overrides![fieldId] : inheritedValues?.ContainsKey(fieldId) == true ? inheritedValues[fieldId] : field["default"];
            bool isMember = member is not null;
            var row = new Grid { ColumnDefinitions = new("*,Auto") };
            Place(row, TemplateValueControl(root, id, field, value, isMember), 0);
            if (overridden) Place(row, Command("↶", () => SetTemplateValue(id, fieldId, null, true, isMember), "恢复来源值"), 0, 1);
            panel.Children.Add(Property(ResourceName(field) + (overridden ? " *" : ""), row));
        }
    }
}