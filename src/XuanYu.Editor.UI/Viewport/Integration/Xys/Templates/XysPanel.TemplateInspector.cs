using Avalonia.Controls;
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
            panel.Children.Add(Property("名称", Hint(definition.Name))); panel.Children.Add(Property("资源 ID", Hint(definition.Id)));
            panel.Children.Add(Command("重命名", () => ResourceName(_section, _resource)));
            InspectorSection("表现资产").Children.Add(AssetPreview(definition.Representation)); return;
        }
        if (_mode == 2)
        {
            var use = definition.Components.Single(c => c.Component.Schema.Id == _field);
            var fields = InspectorSection(use.Component.Name + " · 模板属性");
            AddV2ValueRows(root, template, null, use, fields);
            InspectorSection("表现资产 · 根模板").Children.Add(AssetPreview(definition.Representation));
            return;
        }
        var member = definition.Members.Single(m => m.Id == _field);
        var node = Member(root); var source = _document.Package.Templates[member.TemplateId];
        var panelMember = InspectorSection("引用信息 · " + member.Name);
        panelMember.Children.Add(Property("名称", MemberInput(member.Name, text => Commit(r => Member(r)["name"] = text))));
        panelMember.Children.Add(Property("来源模板", Command(source.Name + " ↗", () => SelectResource("templates", source.Id, source.Members.Count == 0 ? 2 : 3))));
        panelMember.Children.Add(Property("稳定 ID", Hint(member.Id)));
        panelMember.Children.Add(Property("每份展开", Hint(source.EntityCount.ToString())));
        panelMember.Children.Add(Command("编辑来源 / 名称", () => EditMember(false)));
        panelMember.Children.Add(Command("+ 添加 / 恢复组件", () => AddMemberComponent(member)));
        foreach (var use in member.Components)
        {
            string id = use.Component.Schema.Id; var fields = InspectorSection(use.Component.Name + " · 成员属性");
            AddV2ValueRows(root, template, node, use, fields);
            fields.Children.Add(Command("− 移除组件", () => ChangeMemberComponent(member, id, false)));
        }
        InspectorSection("表现资产").Children.Add(Hint("继承来源模板；成员独立表现覆盖待接入。"));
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
}